using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 运行时/编辑期纹理合批打包工具组件，按 Shader 将子节点网格的主贴图与光照贴图合并为图集，
/// 并自动重映射各子网格的 UV 与 UV2 坐标以减少绘制调用。
/// </summary>
[ExecuteInEditMode]
public class TexturePacker : MonoBehaviour
{
	public bool generateLightMapUVs = true;

	public bool generateColorTextures = true;

	public Color generatedMaterialColor = Color.white;

	private Dictionary<Shader, List<Material>> shaderToMaterial = new Dictionary<Shader, List<Material>>();

	private Dictionary<Shader, Material> generatedMaterials = new Dictionary<Shader, Material>();

	private Dictionary<Material, Rect> generatedUVs = new Dictionary<Material, Rect>();

	private Dictionary<Material, Rect> generatedUV2s = new Dictionary<Material, Rect>();

	/// <summary>
	/// 收集子节点所有 MeshFilter 材质，为纯色材质生成 4×4 贴图并按 Shader 打包主贴图与 _LightMap 图集，
	/// 最后替换材质并按图集矩形重映射各子网格的 UV / UV2。
	/// </summary>
	private void Start()
	{
		// 第一阶段：收集所有子节点网格并按 Shader 归类可合批的材质
		List<Component> meshFilters = new List<Component>();
		meshFilters.AddRange(GetComponentsInChildren(typeof(MeshFilter)));
		for (int i = 0; i < meshFilters.Count; i++)
		{
			Renderer meshRenderer = meshFilters[i].GetComponent<Renderer>();
			Vector2[] lightmapUvs = ((MeshFilter)meshFilters[i]).mesh.uv2;
			if ((lightmapUvs == null || lightmapUvs.Length == 0) && generateLightMapUVs)
			{
				Vector2[] primaryUvs = ((MeshFilter)meshFilters[i]).mesh.uv;
				lightmapUvs = new Vector2[primaryUvs.Length];
				Array.Copy(primaryUvs, lightmapUvs, primaryUvs.Length);
				((MeshFilter)meshFilters[i]).mesh.uv2 = lightmapUvs;
			}
			bool onlyGeneratedColorTextures = true;
			if (!(meshRenderer != null) || !meshRenderer.enabled || !(meshRenderer.material != null))
			{
				continue;
			}
			Material[] sharedMaterials = meshRenderer.sharedMaterials;
			if (sharedMaterials == null)
			{
				continue;
			}
			Material[] materialsToInspect = sharedMaterials;
			foreach (Material material in materialsToInspect)
			{
				if (generateColorTextures)
				{
					if (material.mainTexture == null)
					{
						// 为无主贴图的纯色材质生成 4×4 纯色贴图，便于与其他贴图一同打入图集
						Texture2D solidColorTex = new Texture2D(4, 4);
						for (int y = 0; y < solidColorTex.height; y++)
						{
							for (int x = 0; x < solidColorTex.width; x++)
							{
								solidColorTex.SetPixel(x, y, material.color);
							}
						}
						solidColorTex.Apply();
						material.SetTexture("_MainTex", solidColorTex);
						material.color = Color.white;
					}
					else
					{
						onlyGeneratedColorTextures = false;
					}
				}
				// 仅合批未缩放/未偏移（Scale=(1,1)、Offset=(0,0)）且贴图齐全的材质
				if (((material.HasProperty("_LightMap") && (((MeshFilter)meshFilters[i]).mesh.uv2.Length != 0 || generateLightMapUVs) && material.GetTexture("_LightMap") != null) || !material.HasProperty("_LightMap")) && material.mainTextureScale == new Vector2(1f, 1f) && material.mainTextureOffset == Vector2.zero && material.shader != null && material.mainTexture != null)
				{
					if (shaderToMaterial.ContainsKey(material.shader))
					{
						shaderToMaterial[material.shader].Add(material);
						continue;
					}
					shaderToMaterial[material.shader] = new List<Material>();
					shaderToMaterial[material.shader].Add(material);
				}
			}
			// 若该网格全部材质均为自动生成的纯色贴图，将 UV 收敛到色块中心 (0.5, 0.5) 防止边缘采样渗色
			if (generateColorTextures && onlyGeneratedColorTextures)
			{
				Vector2[] meshUvs = ((MeshFilter)meshFilters[i]).mesh.uv;
				for (int uvIndex = 0; uvIndex < meshUvs.Length; uvIndex++)
				{
					meshUvs[uvIndex] = new Vector2(0.5f, 0.5f);
				}
				((MeshFilter)meshFilters[i]).mesh.uv = meshUvs;
			}
		}
		// 第二阶段：按 Shader 分别打包主贴图图集与 _LightMap 图集，记录原材质对应的 UV 矩形
		foreach (Shader shader in shaderToMaterial.Keys)
		{
			Texture2D atlasTexture = new Texture2D(1024, 1024);
			Texture2D[] sourceTextures = new Texture2D[shaderToMaterial[shader].Count];
			generatedMaterials[shader] = new Material(shader);
			for (int texIndex = 0; texIndex < sourceTextures.Length; texIndex++)
			{
				sourceTextures[texIndex] = shaderToMaterial[shader][texIndex].mainTexture as Texture2D;
			}
			Rect[] mainAtlasRects = atlasTexture.PackTextures(sourceTextures, 0, 2048);
			atlasTexture.Apply();
			generatedMaterials[shader].CopyPropertiesFromMaterial(shaderToMaterial[shader][0]);
			generatedMaterials[shader].mainTexture = atlasTexture;
			generatedMaterials[shader].color = generatedMaterialColor;
			for (int lightmapIndex = 0; lightmapIndex < sourceTextures.Length; lightmapIndex++)
			{
				if (shaderToMaterial[shader][lightmapIndex].HasProperty("_LightMap"))
				{
					sourceTextures[lightmapIndex] = shaderToMaterial[shader][lightmapIndex].GetTexture("_LightMap") as Texture2D;
				}
			}
			atlasTexture = new Texture2D(1024, 1024);
			Rect[] lightmapAtlasRects = atlasTexture.PackTextures(sourceTextures, 0, 2048);
			atlasTexture.Apply();
			if (generatedMaterials[shader].HasProperty("_LightMap"))
			{
				generatedMaterials[shader].SetTexture("_LightMap", atlasTexture);
			}
			for (int rectIndex = 0; rectIndex < sourceTextures.Length; rectIndex++)
			{
				generatedUVs[shaderToMaterial[shader][rectIndex]] = mainAtlasRects[rectIndex];
				generatedUV2s[shaderToMaterial[shader][rectIndex]] = lightmapAtlasRects[rectIndex];
			}
		}
		// 第三阶段：遍历网格子网格，替换合批后的共享材质并按去重顶点索引重映射 UV / UV2
		for (int meshIndex = 0; meshIndex < meshFilters.Count; meshIndex++)
		{
			int subMeshCount = ((MeshFilter)meshFilters[meshIndex]).mesh.subMeshCount;
			Material[] meshMaterials = meshFilters[meshIndex].gameObject.GetComponent<Renderer>().sharedMaterials;
			Vector2[] meshPrimaryUvs = ((MeshFilter)meshFilters[meshIndex]).mesh.uv;
			Vector2[] meshLightmapUvs = ((MeshFilter)meshFilters[meshIndex]).mesh.uv2;
			for (int subMeshIndex = 0; subMeshIndex < subMeshCount; subMeshIndex++)
			{
				if (!generatedUVs.ContainsKey(meshMaterials[subMeshIndex]))
				{
					continue;
				}
				Rect mainUvRect = generatedUVs[meshMaterials[subMeshIndex]];
				Rect lightmapUvRect = generatedUV2s[meshMaterials[subMeshIndex]];
				int[] uniqueVertexIndices = DeleteDuplicates(((MeshFilter)meshFilters[meshIndex]).mesh.GetTriangles(subMeshIndex)) as int[];
				meshMaterials[subMeshIndex] = generatedMaterials[meshFilters[meshIndex].gameObject.GetComponent<Renderer>().sharedMaterials[subMeshIndex].shader];
				int[] vertexIndicesToRemap = uniqueVertexIndices;
				foreach (int vertexIndex in vertexIndicesToRemap)
				{
					meshPrimaryUvs[vertexIndex] = new Vector2(meshPrimaryUvs[vertexIndex].x * mainUvRect.width + mainUvRect.x, meshPrimaryUvs[vertexIndex].y * mainUvRect.height + mainUvRect.y);
					if (meshLightmapUvs != null && meshLightmapUvs.Length != 0)
					{
						meshLightmapUvs[vertexIndex] = new Vector2(meshLightmapUvs[vertexIndex].x * lightmapUvRect.width + lightmapUvRect.x, meshLightmapUvs[vertexIndex].y * lightmapUvRect.height + lightmapUvRect.y);
					}
				}
			}
			meshFilters[meshIndex].gameObject.GetComponent<Renderer>().sharedMaterials = meshMaterials;
			((MeshFilter)meshFilters[meshIndex]).mesh.uv = meshPrimaryUvs;
			if (meshLightmapUvs != null && meshLightmapUvs.Length != 0)
			{
				((MeshFilter)meshFilters[meshIndex]).mesh.uv2 = meshLightmapUvs;
			}
		}
	}

	/// <summary>
	/// 对一维数组去重并返回保留首次出现顺序的新数组（避免同一顶点被多次缩放 UV）。
	/// </summary>
	public static Array DeleteDuplicates(Array arr)
	{
		if (arr.Rank != 1)
		{
			throw new ArgumentException("Multiple-dimension arrays are not supported");
		}
		Hashtable seenItems = new Hashtable(arr.Length * 2);
		ArrayList uniqueItems = new ArrayList();
		foreach (object item in arr)
		{
			if (!seenItems.Contains(item))
			{
				uniqueItems.Add(item);
				seenItems.Add(item, null);
			}
		}
		return uniqueItems.ToArray(arr.GetType().GetElementType());
	}
}
