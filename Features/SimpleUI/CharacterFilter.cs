using LO_ClientNetwork;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

using UnityEngine;

namespace Symphony.Features {
	internal class CharacterFilter : MonoBehaviour {
		private const int SLOT_COUNT = 2; // Active 1, 2
		private const int ATTR_COUNT = 4; // NONE, FIRE, ICE, LIGHTNING

		private static bool UseGroup => Conf.SimpleUI.Use_CharacterFilter_Group.Value;
		private static bool UseSkillAttr => Conf.SimpleUI.Use_CharacterFilter_SkillAttr.Value;

		private const string GROUP_ALL = "전체";
		private static readonly string[] AttrNames = ["물리", "화염", "냉기", "전기"];

		internal class State {
			public string Group = null; // null = all
			public readonly bool[,] Attr = new bool[SLOT_COUNT, ATTR_COUNT];

			public State() => this.Reset();

			public void Reset() {
				this.Group = null;
				this.ResetAttr();
			}
			public void ResetAttr() {
				for (var s = 0; s < SLOT_COUNT; s++)
					for (var a = 0; a < ATTR_COUNT; a++)
						this.Attr[s, a] = true;
			}

			public bool IsAllAttr(int slot) {
				for (var a = 0; a < ATTR_COUNT; a++)
					if (!this.Attr[slot, a]) return false;
				return true;
			}
			public bool IsNoneAttr(int slot) {
				for (var a = 0; a < ATTR_COUNT; a++)
					if (this.Attr[slot, a]) return false;
				return true;
			}
		}

		#region State
		private static readonly Dictionary<string, State> States = new();

		private static State GetState(string key) {
			if (!States.TryGetValue(key, out var state))
				States[key] = state = new State();
			return state;
		}
		private static string GetStateKey(Panel_BasePc panel) => panel switch {
			Panel_PcWarehouse => $"{nameof(Panel_PcWarehouse)}.{panel.XGetFieldValue<Panel_PcWarehouse.WAREHOUSETYPE>("_invenType")}",
			Panel_AndroidInventory => $"{nameof(Panel_AndroidInventory)}.{panel.XGetFieldValue<Panel_AndroidInventory.InvenType>("_invenType")}",
			_ => panel.GetType().Name
		};

		// Warehouse from lobby
		public static State WarehouseState
			=> GetState($"{nameof(Panel_PcWarehouse)}.{Panel_PcWarehouse.WAREHOUSETYPE.INVENTYPE_WAREHOUSE}");
		#endregion

		#region Group
		// Normalize regex, to remove suffix
		private static readonly Regex OrdinalSuffix = new(@"\s+(?:\d+|[IVX]+|[Ⅰ-Ⅻ]+)\s*$", RegexOptions.Compiled);
		private static readonly Dictionary<string, string> GroupNames = new(); // Table_PC.Key : normalized name
		private static string NormalizeGroupName(string name) => OrdinalSuffix.Replace(name.Trim(), "");

		private static void BuildGroupNames() {
			GroupNames.Clear();

			var man = SingleTon<DataManager>.Instance;
			var troops = new Dictionary<string, string>();
			foreach (var troop in man.GetTableTroopCategory().Values) {
				if (string.IsNullOrEmpty(troop.Key) || string.IsNullOrEmpty(troop.Squad_Name)) continue;
				troops[troop.Key] = NormalizeGroupName(troop.Squad_Name.Localize());
			}

			foreach (var ch in man.GetTableCharCollection().Values) {
				if (string.IsNullOrEmpty(ch.Char_Key) || string.IsNullOrEmpty(ch.Troop_Category)) continue;
				if (troops.TryGetValue(ch.Troop_Category, out var name))
					GroupNames[ch.Char_Key] = name;
			}
			Plugin.Logger.LogDebug($"[Symphony::SimpleUI] Character groups: {string.Join(", ", GroupNames.Values.Distinct().OrderBy(x => x))}");
		}

		private static string GetGroupName(ClientPcInfo pc)
			=> pc.PCTable != null && GroupNames.TryGetValue(pc.PCTable.Key, out var name) ? name : null;
		#endregion

		#region Skill attribute
		// Skill Key : SKILL_ATTR, -1 if unknown or not exists
		private static readonly Dictionary<string, int> SkillAttrs = new();

		private static int GetSkillAttr(string skillKey) {
			if (SkillAttrs.TryGetValue(skillKey, out var attr)) return attr;

			attr = -1;
			try {
				// raw table for preformance
				var table = SingleTon<DataManager>.Instance.BinaryToTableEach<Dictionary<int, object>>(skillKey, true, "Table_SkillLevel");
				var row = table.OrderBy(x => x.Key).Select(x => x.Value).OfType<Table_SkillLevel>().FirstOrDefault();
				if (row != null) attr = row.MagicSkillAttrType;
			} catch (Exception e) {
				Plugin.Logger.LogWarning($"[Symphony::SimpleUI] Failed to load skill level table of {skillKey}: {e.Message}");
			}
			SkillAttrs[skillKey] = attr;
			return attr;
		}

		// Include CH skills
		private static IEnumerable<string> GetActiveSkills(ClientPcInfo pc, int slot) {
			if (string.IsNullOrEmpty(pc.PCTable?.SkillGroupIndex)) yield break;

			var man = SingleTon<DataManager>.Instance;
			foreach (var skill in man.GetTableSkill(pc.PCTable.SkillGroupIndex, pc.Grade)) {
				if (skill == null || skill.SkillSlotType != slot + 1) continue; // SKILL_SLOT_TYPE.SLOT_1 is 1
				yield return skill.Key;

				var formChange = skill.Matching_Skill_FormChange;
				if (pc.IsChangeChar() && !string.IsNullOrEmpty(formChange) && formChange != "0")
					yield return formChange;
			}
		}

		private static bool IsMatchAttr(State state, ClientPcInfo pc, int slot) {
			if (state.IsNoneAttr(slot)) return false;

			var known = false;
			foreach (var skill in GetActiveSkills(pc, slot)) {
				var attr = GetSkillAttr(skill);
				if (attr < 0 || attr >= ATTR_COUNT) continue;

				if (state.Attr[slot, attr]) return true;
				known = true;
			}
			return !known; // Skip if no active skills, for upgrade dummy chars
		}

		private IEnumerator PreloadSkillAttrs() {
			var sw = Stopwatch.StartNew();
			foreach (var pc in SingleTon<DataManager>.Instance.GetAllPc().ToArray()) {
				if (pc == null || pc.IsModulePc()) continue;

				for (var slot = 0; slot < SLOT_COUNT; slot++) {
					foreach (var skill in GetActiveSkills(pc, slot).ToArray())
						GetSkillAttr(skill);

					// to prevent freezing
					if (sw.ElapsedMilliseconds >= 3) {
						yield return null;
						sw.Restart();
					}
				}
			}
		}
		#endregion

		public static bool IsMatch(State state, ClientPcInfo pc) {
			if (UseGroup && state.Group != null && GetGroupName(pc) != state.Group) return false;
			if (!UseSkillAttr || pc.IsModulePc()) return true;

			for (var slot = 0; slot < SLOT_COUNT; slot++)
				if (!state.IsAllAttr(slot) && !IsMatchAttr(state, pc, slot)) return false;
			return true;
		}

		#region Patches
		public static void Patch_BasePc_Start(Panel_BasePc __instance) {
			if (!UseGroup && !UseSkillAttr) return;

			try {
				var filter = __instance.gameObject.AddComponent<CharacterFilter>();
				filter.panel = __instance;
				filter.state = GetState(GetStateKey(__instance));

				// Disabled one has no UI, do not keep its last state
				if (!UseGroup) filter.state.Group = null;
				if (!UseSkillAttr) filter.state.ResetAttr();

				if (UseGroup) BuildGroupNames();
				filter.StartCoroutine(filter.Build());
				if (UseSkillAttr) filter.StartCoroutine(filter.PreloadSkillAttrs());
			} catch (Exception e) {
				Plugin.Logger.LogError(e);
			}
		}
		public static void Patch_BasePc_IsFilterBodyType(Panel_BasePc __instance, ClientPcInfo pcInfo, ref bool __result) {
			if (!__result) return;
			if (!__instance.TryGetComponent<CharacterFilter>(out var filter) || filter.state == null) return;

			__result = IsMatch(filter.state, pcInfo);
		}
		public static void Patch_BasePc_InitPCFilter(Panel_BasePc __instance) {
			if (__instance.TryGetComponent<CharacterFilter>(out var filter) && filter.state != null)
				filter.ResetFilter();
		}
		#endregion

		#region UI
		private Panel_BasePc panel;
		private State state;

		private UILabel lblGroup;
		private readonly UIToggle[,] toggles = new UIToggle[SLOT_COUNT, ATTR_COUNT];

		private Transform folder;
		private float columnX; // Center of the filter column when UI was built, local position of folder
		private Transform sortAnchor; // Keeps game's own anchor, reference of horizontal position
		private float sortOffsetX;
		private Transform filterScroll;
		private UISprite buttonSprite; // Source of plain round box
		private UILabel buttonLabel;
		private GameObject groupPopup;

		private void ResetFilter() {
			this.state.Reset();
			foreach (var toggle in this.toggles)
				if (toggle != null) toggle.Set(true, false);
			this.UpdateGroupLabel();
		}
		private void UpdateGroupLabel() {
			if (this.lblGroup != null) this.lblGroup.text = this.state.Group ?? GROUP_ALL;
		}

		private IEnumerator Build() {
			yield return null; // Wait for the anchors to be applied

			try {
				this.BuildUI();
			} catch (Exception e) {
				Plugin.Logger.LogError(e);

				// User cannot change filter without UI, so do not filter
				this.state.Reset();
				this.panel.ToogleChange();
			}
		}

		private void BuildUI() {
			var toggleGrade = this.panel.XGetFieldValue<UIToggle[]>("_toggleGrade");
			var toggleType = this.panel.XGetFieldValue<UIToggle[]>("_toggleType");

			var filter = toggleGrade[0].transform;
			while (filter != null && filter.name != "Filter") filter = filter.parent;
			if (filter == null) throw new Exception("[Symphony::SimpleUI] Failed to find Filter on character list");

			this.folder = filter.parent;

			var btnSortOpen = this.folder.Find("AnchorSortBtn/BtnSortOpen")
				?? throw new Exception("[Symphony::SimpleUI] Failed to find BtnSortOpen on character list");
			this.buttonSprite = btnSortOpen.GetComponent<UISprite>();
			this.buttonLabel = btnSortOpen.Find("lblSort").GetComponent<UILabel>();

			var titleTemplate = toggleGrade[0].transform.parent.Find("TitleLb").GetComponent<UILabel>();

			// Center of the filter column
			this.columnX = toggleGrade.Average(x => this.folder.InverseTransformPoint(x.transform.position).x);
			this.sortAnchor = btnSortOpen.parent;
			this.sortOffsetX = this.columnX - this.folder.InverseTransformPoint(this.sortAnchor.position).x;

			#region Measure
			var top = this.folder.Find("DecoSp").localPosition.y - 4f; // Separator under the sort buttons
			var bottom = this.panel switch { // Top of the buttons at the bottom of screen
				Panel_PcWarehouse => -338f,
				Panel_PresetInventory => -422f,
				_ => -530f
			} - this.panel.transform.InverseTransformPoint(this.folder.position).y;

			var contentBottom = toggleGrade
				.Concat(toggleType)
				.Concat(this.panel.XGetFieldValue<UIToggle[]>("_toggleRole"))
				.Concat(this.panel.XGetFieldValue<UIToggle[]>("_toggleBody"))
				.Append(this.panel.XGetFieldValue<UIToggle>("_toggleMat"))
				.Where(x => x != null && x.transform.IsChildOf(filter))
				.Min(x => this.folder.InverseTransformPoint(x.transform.position).y - x.GetComponent<UIWidget>().height * 0.5f);
			#endregion

			#region Wrap with ScrollView
			// Anchors overwrites position while scrolling
			foreach (var rect in filter.GetComponentsInChildren<UIRect>(true)) {
				if (rect.isAnchored) rect.SetAnchor((Transform)null);
			}

			var sv = CreateScrollView(
				"Symphony_FilterScroll", this.folder,
				this.folder.GetComponentInParent<UIPanel>().depth + 1,
				new Vector4(this.columnX, (top + bottom) * 0.5f, 312f, top - bottom)
			);
			var svPanel = sv.GetComponent<UIPanel>();
			this.filterScroll = sv.transform;

			// Sort menu should be above of the filters
			foreach (var p in this.folder.GetComponentsInChildren<UIPanel>(true)) {
				if (p != svPanel && p.transform != this.folder && p.depth <= svPanel.depth)
					p.depth = svPanel.depth + 1;
			}

			filter.SetParent(sv.transform, true);
			#endregion

			#region Contents
			var y = contentBottom;

			void AddTitle(string id, string text) {
				y -= 9f; // Same gaps as original filters

				var lbl = Clone(titleTemplate.gameObject, $"Symphony_Title_{id}", filter).GetComponent<UILabel>();
				lbl.text = text;

				var x = this.folder.InverseTransformPoint(titleTemplate.transform.position).x;
				SetPosition(lbl.transform, x, y - 30f); // Pivot is BottomLeft
				y -= 30f + 13f;
			}
			void SetPosition(Transform t, float x, float posY)
				=> t.position = this.folder.TransformPoint(new Vector3(x, posY, 0f));

			if (UseGroup) {
				AddTitle("Group", "소속 그룹");

				var go = Clone(btnSortOpen.gameObject, "Symphony_Group", filter);
				SetPosition(go.transform, this.columnX, y - 33f);
				y -= 66f;

				go.transform.Find("lblArrow")?.gameObject.SetActive(false);

				this.lblGroup = go.transform.Find("lblSort").GetComponent<UILabel>();
				this.lblGroup.overflowMethod = UILabel.Overflow.ShrinkContent;
				this.lblGroup.width = 148;
				this.UpdateGroupLabel();

				var btn = go.GetComponent<UIButton>();
				btn.onClick.Clear();
				btn.onClick.Add(new EventDelegate(this.OpenGroupPopup));
			}

			if (UseSkillAttr) {
				var attrAtlas = SingleTon<ResourceManager>.Instance.LoadUIPrefab("Panel_CharacterDetails")?
					.GetComponent<Panel_CharacterDetails>()?
					.XGetFieldValue<UISprite>("_sprSkillAttr")?
					.atlas;

				for (var slot = 0; slot < SLOT_COUNT; slot++) {
					AddTitle($"Active{slot + 1}", $"액티브 {slot + 1}");

					for (var attr = 0; attr < ATTR_COUNT; attr++) {
						var toggle = this.CreateAttrToggle(toggleType[0], filter, slot, attr, attrAtlas);
						SetPosition(toggle.transform, this.columnX + (attr - 1.5f) * 64f, y - 31f);
						this.toggles[slot, attr] = toggle;
					}
					y -= 62f;
				}
			}
			y -= 16f;
			#endregion

			{ // Covers whole contents, to be draggable and keep paddings while scrolling
				var area = CreateBox("Symphony_FilterArea", filter, 300, Mathf.RoundToInt(top - y), -100);
				SetPosition(area.transform, this.columnX, (top + y) * 0.5f);
			}

			foreach (var col in filter.GetComponentsInChildren<Collider>(true)) {
				if (!col.TryGetComponent<UIDragScrollView>(out var drag))
					drag = col.gameObject.AddComponent<UIDragScrollView>();
				drag.scrollView = sv;
			}

			NGUITools.MarkParentAsChanged(filter.gameObject);
			sv.ResetPosition();
		}

		private UIToggle CreateAttrToggle(UIToggle template, Transform parent, int slot, int attr, INGUIAtlas atlas) {
			var go = Clone(template.gameObject, $"Symphony_Active{slot + 1}_{(SKILL_ATTR)attr}", parent);
			go.transform.localScale = Vector3.one * (62f / 74f); // To fit 4 buttons in a row

			var toggle = go.GetComponent<UIToggle>();
			var on = toggle.activeSprite;

			var locked = go.transform.Find("Lock");
			if (locked != null) locked.gameObject.SetActive(false);

			foreach (var lbl in go.GetComponentsInChildren<UILabel>(true))
				lbl.text = AttrNames[attr];

			var spriteName = StringHelper.GetSkillAttrIconName((SKILL_ATTR)attr);
			var sprite = atlas?.GetSprite(spriteName);
			foreach (var icon in go.GetComponentsInChildren<UISprite>(true)) {
				if (icon.gameObject == go || icon == on) continue;
				if (locked != null && icon.transform.IsChildOf(locked)) continue;

				if (sprite == null) { // Label only
					icon.gameObject.SetActive(false);
					continue;
				}
				icon.atlas = atlas;
				icon.spriteName = spriteName;
				icon.color = icon.transform.IsChildOf(on.transform) ? Color.white : Color.gray;

				// Fit to the space above of label, with keeping original ratio
				var w = sprite.width + sprite.paddingLeft + sprite.paddingRight;
				var h = sprite.height + sprite.paddingTop + sprite.paddingBottom;
				var scale = Mathf.Min(70f / w, 44f / h);
				icon.keepAspectRatio = UIWidget.AspectRatioSource.Free;
				icon.type = UIBasicSprite.Type.Simple;
				icon.width = Mathf.RoundToInt(w * scale);
				icon.height = Mathf.RoundToInt(h * scale);
			}

			toggle.enabled = true; // Source might be locked
			if (go.TryGetComponent<Collider>(out var col)) col.enabled = true;

			toggle.group = 0;
			toggle.startOnChange = false;
			toggle.onChange.Clear();
			toggle.Set(this.state.Attr[slot, attr], false);
			toggle.onChange.Add(new EventDelegate(() => {
				this.state.Attr[slot, attr] = toggle.value;
				this.panel.ToogleChange();
			}));
			return toggle;
		}

		// Screen ratio can be changed anytime by resizing window
		private void LateUpdate() => this.UpdateLayout();

		private void UpdateLayout() {
			if (this.filterScroll == null || this.sortAnchor == null) return;

			static void SetLocalX(Transform t, float x) {
				var pos = t.localPosition;
				if (Mathf.Abs(pos.x - x) < 0.5f) return;

				pos.x = x;
				t.localPosition = pos;
			}

			var x = this.folder.InverseTransformPoint(this.sortAnchor.position).x + this.sortOffsetX;
			SetLocalX(this.filterScroll, x - this.columnX);

			if (this.groupPopup != null) {
				var world = this.folder.TransformPoint(new Vector3(x, 0f, 0f));
				SetLocalX(this.groupPopup.transform, this.panel.transform.InverseTransformPoint(world).x);
			}
		}

		private void OpenGroupPopup() {
			this.CloseGroupPopup();

			const int WIDTH = 325;
			const int HEIGHT = 900;
			const int ROW_HEIGHT = 60;

			var groups = SingleTon<DataManager>.Instance.GetAllPc()
				.Select(GetGroupName)
				.Append(this.state.Group)
				.Where(x => !string.IsNullOrEmpty(x))
				.Distinct()
				.OrderBy(x => x, StringComparer.Create(Common.GetCultureInfo() ?? CultureInfo.CurrentCulture, false))
				.Prepend(null) // All
				.ToArray();

			// Should be above of all other panels in this screen
			var depth = this.panel.GetComponentsInChildren<UIPanel>(true)
				.Select(x => x.depth)
				.Where(x => x < 1000) // Screen side covers
				.Max() + 1;

			var popup = new GameObject("Symphony_GroupPopup") { layer = this.folder.gameObject.layer };
			this.groupPopup = popup;
			Attach(popup.transform, this.panel.transform);
			this.UpdateLayout();
			popup.AddComponent<UIPanel>().depth = depth;

			var blocker = CreateBox("Blocker", popup.transform, 8000, 4000, 0);
			UIEventListener.Get(blocker.gameObject).onClick = _ => this.CloseGroupPopup();

			var bg = this.CreateSprite("Bg", popup.transform, WIDTH, HEIGHT, 1, new Color(0f, 0.05f, 0.09f, 0.98f));

			var sv = CreateScrollView(
				"ScrollView", popup.transform, depth + 1,
				new Vector4(0f, 0f, WIDTH - 10, HEIGHT - 20)
			);
			bg.gameObject.AddComponent<UIDragScrollView>().scrollView = sv;

			var selected = 0;
			for (var i = 0; i < groups.Length; i++) {
				var group = groups[i];
				var isSelected = group == this.state.Group;
				if (isSelected) selected = i;

				var row = this.CreateSprite(
					$"Group_{i}", sv.transform, WIDTH - 30, ROW_HEIGHT - 6, 2,
					isSelected ? new Color(1f, 0.81f, 0.02f) : new Color(0.16f, 0.16f, 0.16f)
				);
				row.transform.localPosition = new Vector3(0f, -i * ROW_HEIGHT, 0f);
				row.gameObject.AddComponent<UIDragScrollView>().scrollView = sv;

				var lbl = Clone(this.buttonLabel.gameObject, "Label", row.transform).GetComponent<UILabel>();
				lbl.pivot = UIWidget.Pivot.Center;
				lbl.alignment = NGUIText.Alignment.Center;
				lbl.overflowMethod = UILabel.Overflow.ShrinkContent;
				lbl.width = WIDTH - 50;
				lbl.height = 34;
				lbl.depth = 3;
				lbl.color = isSelected ? Color.black : Color.white;
				lbl.text = group ?? GROUP_ALL;
				lbl.transform.localPosition = Vector3.zero;

				UIEventListener.Get(row.gameObject).onClick = _ => {
					this.CloseGroupPopup();
					if (this.state.Group == group) return;

					this.state.Group = group;
					this.UpdateGroupLabel();
					this.panel.ToogleChange();
				};
			}

			NGUITools.MarkParentAsChanged(popup);
			sv.ResetPosition();

			// Show selected group on center if possible
			var scroll = Mathf.Clamp(
				selected * ROW_HEIGHT - HEIGHT * 0.5f,
				0f,
				Mathf.Max(0f, groups.Length * ROW_HEIGHT - (HEIGHT - 20))
			);
			if (scroll > 0f) sv.MoveRelative(new Vector3(0f, scroll, 0f));
		}
		private void CloseGroupPopup() {
			if (this.groupPopup == null) return;

			this.groupPopup.SetActive(false); // Destroy is delayed
			Destroy(this.groupPopup);
			this.groupPopup = null;
		}
		#endregion

		#region UI Helpers
		private static void Attach(Transform t, Transform parent) {
			t.SetParent(parent, false);
			t.localPosition = Vector3.zero;
			t.localRotation = Quaternion.identity;
			t.localScale = Vector3.one;
		}

		private static GameObject Clone(GameObject source, string name, Transform parent) {
			var go = Instantiate(source, parent, false);
			go.name = name;
			go.SetActive(true);

			// UILocalize overwrites text
			foreach (var loc in go.GetComponentsInChildren<UILocalize>(true))
				DestroyImmediate(loc);
			return go;
		}

		private static T CreateWidget<T>(string name, Transform parent, int width, int height, int depth) where T : UIWidget {
			var go = new GameObject(name) { layer = parent.gameObject.layer };
			Attach(go.transform, parent);

			var widget = go.AddComponent<T>();
			widget.width = width;
			widget.height = height;
			widget.depth = depth;

			go.AddComponent<BoxCollider>().size = new Vector3(width, height, 1f);
			return widget;
		}
		private static UIWidget CreateBox(string name, Transform parent, int width, int height, int depth)
			=> CreateWidget<UIWidget>(name, parent, width, height, depth);
		private UISprite CreateSprite(string name, Transform parent, int width, int height, int depth, Color color) {
			var sprite = CreateWidget<UISprite>(name, parent, width, height, depth);
			sprite.atlas = this.buttonSprite.atlas;
			sprite.spriteName = this.buttonSprite.spriteName;
			sprite.type = this.buttonSprite.type;
			sprite.color = color;
			return sprite;
		}

		private static UIScrollView CreateScrollView(string name, Transform parent, int depth, Vector4 clip) {
			var go = new GameObject(name) { layer = parent.gameObject.layer };
			Attach(go.transform, parent);

			var panel = go.AddComponent<UIPanel>();
			panel.depth = depth;
			panel.clipping = UIDrawCall.Clipping.SoftClip;
			panel.clipSoftness = new Vector2(1f, 4f);
			panel.baseClipRegion = clip;

			var sv = go.AddComponent<UIScrollView>();
			sv.XSetFieldValue("scale", Vector3.zero); // Awake overwrites movement by this if object was inactive
			sv.movement = UIScrollView.Movement.Vertical;
			sv.restrictWithinPanel = true;
			sv.disableDragIfFits = true;
			return sv;
		}
		#endregion
	}
}
