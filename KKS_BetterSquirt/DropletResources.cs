using System;
using UnityEngine;

namespace KK_BetterSquirt
{
	// Own the replacement material on the clone, never change the shared prefab.
	public sealed class DropletResources : MonoBehaviour
	{
		const string GrabShader = "MeshWaterFX/MWFXBumpDistortWaterBlend";
		const string AddShader = "Particles/Additive";
		internal static void Apply(ParticleSystem particles)
		{
			try
			{
				if (particles == null) return;
				var renderers = particles.GetComponentsInChildren<ParticleSystemRenderer>(true);
				Shader additive = null;
				foreach (var r in renderers)
				{
					var m = r.sharedMaterial;
					if (m != null && m.shader != null && m.shader.name == AddShader && m.shader.isSupported)
					{
						additive = m.shader;
						break;
					}
				}
				if (additive == null)
				{
					Debug.LogWarning("[KKS_BetterSquirt] No supported additive particle shader in this effect. Keeping original materials.");
					return;
				}

				int count = 0;
				foreach (var r in renderers)
				{
					if (r.renderMode != ParticleSystemRenderMode.Mesh) continue;
					var m = r.sharedMaterial;
					if (m == null || m.shader == null || m.shader.name != GrabShader ||
						!m.name.StartsWith("SphereLiquidBlend", StringComparison.Ordinal)) continue;
					var owner = particles.GetComponent<DropletResources>();
					if (owner == null) owner = particles.gameObject.AddComponent<DropletResources>();
					r.sharedMaterial = owner.GetMaterial(additive, m.renderQueue);
					count++;
				}
				Debug.Log("[KKS_BetterSquirt] Replaced refractive droplet renderers on this instance: " + count);
			}
			catch (Exception error)
			{
				Debug.LogWarning("[KKS_BetterSquirt] Droplet material setup failed: " + error);
			}
		}

		Material material;
		Texture2D mask;

		internal Material GetMaterial(Shader shader, int queue)
		{
			if (material != null) return material;
			const int width = 64, height = 32;
			var pixels = new Color32[width * height];
			// The mesh uses spherical UVs. Fade the two highlights at the poles, wrap at the seam.
			// The additive pass draws both sides, so use a low base opacity.
			for (int y = 0; y < height; y++)
			{
				double lat = Math.PI * ((y + 0.5) / height - 0.5);
				for (int x = 0; x < width; x++)
				{
					double lon = Math.PI * 2 * (x + 0.5) / width;
					double dot = Math.Cos(lat) * Math.Cos(lon) * 0.8 + Math.Sin(lat) * 0.6;
					double alpha = 0.035 + 0.37 * Math.Pow(Math.Max(0, dot), 24)
										 + 0.11 * Math.Pow(Math.Max(0, -dot), 10);
					pixels[y * width + x] = new Color32(255, 255, 255, (byte)(255 * alpha));
				}
			}
			mask = new Texture2D(width, height, TextureFormat.RGBA32, true, true);
			mask.name = "Droplet highlight mask";
			mask.wrapModeU = TextureWrapMode.Repeat;
			mask.wrapModeV = TextureWrapMode.Clamp;
			mask.SetPixels32(pixels);
			mask.Apply(true, true);
			material = new Material(shader);
			material.name = "Droplet highlights";
			material.mainTexture = mask;
			material.SetColor("_TintColor", new Color(0.48f, 0.49f, 0.5f, 0.45f));
			material.renderQueue = queue;
			return material;
		}

		void OnDestroy()
		{
			if (material != null) Destroy(material);
			if (mask != null) Destroy(mask);
		}
	}
}
