using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using static HParticleCtrl;

namespace KK_BetterSquirt
{
	internal static class ParticleBinding
	{
		// KKS assigns both HParticleCtrl instances the same dictionary. Once the first
		// controller has loaded an entry, the second can still point at the first body.
		internal static ParticleInfo Read(Traverse scene, string field)
		{
			var ctrl = scene.Field(field).GetValue<HParticleCtrl>();
			if (ctrl == null) return null;
			var entries = Traverse.Create(ctrl).Field("dicParticle").GetValue<Dictionary<int, ParticleInfo>>();
			if (entries == null || !entries.TryGetValue(2, out var info) || info?.particle == null)
				return null;
			return info;
		}

		internal static ParticleSystem ForBody(ChaControl character, ParticleInfo info, out bool owned)
		{
			owned = false;
			if (character == null || character.objBodyBone == null || info?.particle == null)
				return null;

			var body = character.objBodyBone.transform;
			var source = info.particle;
			var parent = source.transform.parent;
			if (parent != null && parent.IsChildOf(body))
				return source;

			// Resolve inside this character only. Never move a game-owned effect or
			// write a per-character reference back into the shared dictionary.
			var boneName = string.IsNullOrEmpty(info.nameParent) ? parent?.name : info.nameParent;
			if (string.IsNullOrEmpty(boneName)) return null;
			var target = body.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == boneName);
			if (target == null) return null;

			// Keep an independent vanilla fallback for in-game changes to Improved Particles.
			var copy = Object.Instantiate(source, target, false);
			copy.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
			owned = true;
			return copy;
		}
	}
}
