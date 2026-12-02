using System;
using System.Collections.Generic;

using UnityEngine;

namespace Symphony.Features {
	internal class CharacterBenefit : MonoBehaviour {
		#region Effect renderer
		private class EffectRenderer : MonoBehaviour {
			private static EffectRenderer instance;
			private static int users = 0;

			public RenderTexture Normal, NormalBack, Final;

			public static EffectRenderer Get() {
				if (instance != null) return instance;

				var book = SingleTon<ResourceManager>.Instance.LoadUIPrefab("Panel_CharacterBook")
					?? throw new Exception("[Symphony::SimpleUI] Failed to load Panel_CharacterBook");
				var source = book.transform.Find("VoteBenefitEffect");
				if (source == null) throw new Exception("[Symphony::SimpleUI] Failed to find VoteBenefitEffect");

				// Same parent with Scrapbook, effects depend on the scale of UIRoot
				var go = Instantiate(source.gameObject, UIRoot.list[0].transform, false);
				go.name = "Symphony_BenefitEffect";
				go.transform.localPosition = source.localPosition * 2f; // Do not overlap with the one of Scrapbook

				var ret = go.AddComponent<EffectRenderer>();
				ret.Normal = CreateTexture(go, "CameraVoteBenefitNormal");
				ret.NormalBack = CreateTexture(go, "CameraVoteBenefitNormalBack");
				ret.Final = CreateTexture(go, "CameraVoteBenefitFinal");
				go.SetActive(users > 0);
				return instance = ret;
			}
			private static RenderTexture CreateTexture(GameObject go, string camera) {
				var ret = CommonUtils.GetRenderTexture(784, 1112); // Same size with Scrapbook
				ret.Create();
				go.transform.Find(camera).GetComponent<Camera>().targetTexture = ret;
				return ret;
			}

			public static void Use(bool use) {
				users += use ? 1 : -1;
				if (instance != null && instance.gameObject.activeSelf != users > 0)
					instance.gameObject.SetActive(users > 0);
			}

			private void OnDestroy() {
				foreach (var cam in this.GetComponentsInChildren<Camera>(true))
					cam.targetTexture = null;
				CommonUtils.ReleaseRenderTexture(this.Normal);
				CommonUtils.ReleaseRenderTexture(this.NormalBack);
				CommonUtils.ReleaseRenderTexture(this.Final);
			}
		}
		#endregion

		#region Target
		// Table_PC.Key : Table_CharCollection.Key, benefit list is based on the latter
		private static readonly Dictionary<string, string> CollectionKeys = new();

		private static string GetCollectionKey(string pcKey) {
			if (CollectionKeys.Count == 0) {
				foreach (var ch in SingleTon<DataManager>.Instance.GetTableCharCollection().Values) {
					if (!string.IsNullOrEmpty(ch.Char_Key))
						CollectionKeys[ch.Char_Key] = ch.Key;
				}
			}
			return CollectionKeys.TryGetValue(pcKey, out var key) ? key : null;
		}
		#endregion

		#region Patches
		private static bool failed = false;

		public static void Patch_Cell_UpdateData(UIReuseScrollViewCell __instance, IReuseCellData CellData) {
			if (failed || CellData is not ItemCellInvenCharacter cell) return;

			try {
				var benefit = __instance.GetComponentInChildren<CharacterBenefit>(true);

				var normal = false;
				var final = false;
				if (Conf.SimpleUI.Display_Benefit_CharList.Value && cell.pcInfo?.PCTable != null) {
					var key = GetCollectionKey(cell.pcInfo.PCTable.Key);
					if (key != null) {
						normal = SingleTon<DataManager>.Instance.NormalVoteBenefitList?.Contains(key) ?? false;
						final = SingleTon<DataManager>.Instance.FinalVoteBenefitList?.Contains(key) ?? false;
					}
				}

				if (benefit == null) {
					if (!normal && !final) return;
					benefit = Create(__instance);
				}
				benefit.Display(normal, final);
			} catch (Exception e) {
				failed = true; // Called for every cell, do not repeat
				Plugin.Logger.LogError(e);
			}
		}
		#endregion

		#region Cell
		private UITexture texNormal, texNormalBack, texFinal;

		private static CharacterBenefit Create(UIReuseScrollViewCell cell) {
			var book = SingleTon<ResourceManager>.Instance.LoadUIPrefabObject("UICharacterBook").GetComponent<UICharacterBook>();
			var bookFrame = book.transform.Find("Sprite").GetComponent<UIWidget>();

			var frame = cell.XGetFieldValue<GameObject[]>("_goRankFrame")[0].GetComponent<UIWidget>();

			var go = new GameObject("Symphony_Benefit") { layer = cell.gameObject.layer };
			go.SetActive(false);
			go.transform.SetParent(frame.transform.parent, false);
			go.transform.localPosition = frame.transform.localPosition;

			// Fit to the frame of this cell
			go.transform.localScale = new Vector3(
				(float)frame.width / bookFrame.width,
				(float)frame.height / bookFrame.height,
				1f
			);

			// Textures are larger than cell, exclude from scroll area
			go.AddComponent<ignoreTabel>();

			UITexture Clone(string field) {
				var source = book.XGetFieldValue<UITexture>(field);
				var tex = Instantiate(source.gameObject, go.transform, false).GetComponent<UITexture>();
				tex.transform.localPosition = source.transform.localPosition - bookFrame.transform.localPosition;
				return tex;
			}
			var ret = go.AddComponent<CharacterBenefit>();
			ret.texNormal = Clone("_VoteBenefitNormal");
			ret.texNormalBack = Clone("_VoteBenefitNormalBack");
			ret.texFinal = Clone("_VoteBenefitFinal");
			return ret;
		}

		private void Display(bool normal, bool final) {
			if (normal || final) {
				var renderer = EffectRenderer.Get();
				this.texNormal.mainTexture = renderer.Normal;
				this.texNormalBack.mainTexture = renderer.NormalBack;
				this.texFinal.mainTexture = renderer.Final;
			}
			this.texNormal.gameObject.SetActive(normal);
			this.texNormalBack.gameObject.SetActive(normal);
			this.texFinal.gameObject.SetActive(final);
			this.gameObject.SetActive(normal || final);
		}

		private void OnEnable() => EffectRenderer.Use(true);
		private void OnDisable() => EffectRenderer.Use(false);
		#endregion
	}
}
