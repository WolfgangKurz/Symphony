using HarmonyLib;

using Symphony.UI;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

using UnityEngine;

namespace Symphony.Features {
	internal partial class Experimental {
		/// <summary>
		/// Advanced search (condition based filtering) for character list / selection screens.
		/// While any condition is applied, in-game Grade/Type/Role/Body/Module filters are ignored.
		/// </summary>
		internal static class AdvSearch {
			#region Condition model
			public enum Category {
				Rarity,
				Class,
				Role,
				Body,
				Stat,
				ActiveTarget,
				ActiveNoGuard,
				ActiveGrid,
				Elem,
				Buff,
				BuffName,
			}
			public enum Compare {
				Equal,
				NotEqual,
				Less,
				LessEqual,
				Bigger,
				BiggerEqual,
				FromTo, // A ~ B, includes A and B
				Exists,
				NotExists,
			}
			public enum Slot {
				AnySlot,
				AnyActive,
				Active1,
				Active2,
				Passive,
			}
			public enum Stat {
				ATK,
				DEF,
				HP,
				ACC,
				EVA,
				CRI,
				SPD,
				Res_Fire,
				Res_Ice,
				Res_Lightning,
			}

			public const int STAT_GRADE_BASE = -1;
			public const int STAT_GRADE_LAST = -2;

			public class Condition {
				/// <summary>Combined with next condition by AND (otherwise OR)</summary>
				public bool And = false;

				public Category Category = Category.Rarity;
				public Compare Compare = Compare.LessEqual;

				public int Grade1 = 5, Grade2 = 5;
				public int Class = (int)ACTOR_CLASS.TROOPER;
				public int Role = (int)ROLE_TYPE.NUKER;
				public int Body = (int)ACTOR_BODY_TYPE.ANDROID;

				public Stat Stat = Stat.ATK;
				public int StatGrade = STAT_GRADE_BASE;
				public string Level = "100";
				public string Value1 = "100", Value2 = "100";

				public Slot ActiveSlot = Slot.AnyActive;
				public int? SkillTarget; // TARGET_TYPE.OUR or TARGET_TYPE.ENEMY
				public int? Elem;

				public Slot BuffSlot = Slot.AnySlot;
				public int? BuffClass, BuffRole, BuffBody;
				public int? BuffTarget, BuffTrigger, BuffAttr, BuffOverlap, BuffErase;
				public int? Buff;
				public int? RemoveBuff; // Target buff type of STAGE_REMOVE_XXX
				public int? RemoveAttr; // Target buff attribute of STAGE_REMOVE_BUFF_KEY_ALL_ATTRTYPE
				public string Name = "";

				/// <summary>Last rendered height, UI only</summary>
				public float Height = 24f;

				public Condition Clone() => (Condition)this.MemberwiseClone();

				public bool IsLevelBasedStat => this.Stat is Stat.ATK or Stat.DEF or Stat.HP;
				public bool RequiresSkill => this.Category is
					Category.ActiveTarget or Category.ActiveNoGuard or Category.ActiveGrid or
					Category.Elem or Category.Buff or Category.BuffName;

				public bool IsValid() {
					if (this.Category != Category.Stat) return true;
					if (!TryNumber(this.Value1, out _)) return false;
					if (this.Compare == Compare.FromTo && !TryNumber(this.Value2, out _)) return false;
					return !this.IsLevelBasedStat || TryLevel(this.Level, out _);
				}
			}

			public static bool TryNumber(string text, out double value)
				=> double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
			public static bool TryLevel(string text, out int value)
				=> int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value >= 1 && value <= 120;

			private static readonly Compare[] Compares_Full = [
				Compare.Equal, Compare.NotEqual, Compare.Less, Compare.LessEqual, Compare.Bigger, Compare.BiggerEqual, Compare.FromTo
			];
			private static readonly Compare[] Compares_YN = [Compare.Equal, Compare.NotEqual];
			private static readonly Compare[] Compares_ENYN = [Compare.Equal, Compare.NotEqual, Compare.Exists, Compare.NotExists];
			public static Compare[] GetCompares(Category category) => category switch {
				Category.Rarity or Category.Stat => Compares_Full,
				Category.Buff => [],
				Category.BuffName => Compares_ENYN,
				_ => Compares_YN,
			};
			#endregion

			#region Apply
			private static Condition[][] Groups = []; // OR of ANDs
			public static Condition[] Applied { get; private set; } = [];
			public static bool Active => Conf.Experimental.Use_AdvSearch.Value && Groups.Length > 0;

			public static void Apply(IEnumerable<Condition> conditions) {
				var list = conditions.Select(x => x.Clone()).ToArray();

				var groups = new List<Condition[]>();
				var current = new List<Condition>();
				foreach (var c in list) {
					current.Add(c);
					if (!c.And) {
						groups.Add(current.ToArray());
						current.Clear();
					}
				}
				if (current.Count > 0) groups.Add(current.ToArray());

				Applied = list;
				Groups = groups.ToArray();
				RefreshPanels();
			}
			private static void RefreshPanels() {
				Attached.RemoveAll(x => x.Panel == null || x.Button == null);
				foreach (var ui in Attached.ToArray()) {
					UpdateUI(ui);
					if (ui.Panel.isActiveAndEnabled) {
						// Original clears search text if this flag is not set
						var input = ui.Panel.XGetFieldValue<UIInput>("_inputSearch");
						if (!string.IsNullOrEmpty(input?.value))
							ui.Panel.XSetFieldValue("_searchPC", true);

						ui.Panel.ToogleChange();
					}
				}
			}
			#endregion

			#region Match
			public static bool Match(ClientPcInfo pc) {
				if (pc?.PCTable == null || pc.IsModulePc()) return false;

				foreach (var group in Groups) {
					var matched = true;
					foreach (var c in group) {
						if (!Match(c, pc)) {
							matched = false;
							break;
						}
					}
					if (matched) return true;
				}
				return false;
			}
			private static bool Match(Condition c, ClientPcInfo pc) {
				var table = pc.PCTable;
				switch (c.Category) {
					case Category.Rarity:
						return DoCompare(c.Compare, pc.Grade, c.Grade1, c.Grade2);
					case Category.Class:
						return (table.ActorClassType == c.Class) == (c.Compare == Compare.Equal);
					case Category.Role:
						return (table.RoleType == c.Role) == (c.Compare == Compare.Equal);
					case Category.Body:
						return (table.ActorBodyType == c.Body) == (c.Compare == Compare.Equal);

					case Category.Stat: {
						if (!TryGetStat(c, pc, out var stat)) return false;
						TryNumber(c.Value1, out var v1);
						TryNumber(c.Value2, out var v2);
						return DoCompare(c.Compare, stat, v1, v2);
					}

					case Category.ActiveTarget: {
						var eq = c.Compare == Compare.Equal;
						if (!c.SkillTarget.HasValue) return eq;

						var isEnemy = c.SkillTarget.Value == (int)TARGET_TYPE.ENEMY;
						return GetSkills(pc, c.ActiveSlot).Any(x => (x.IsEnemyTarget == isEnemy) == eq);
					}
					case Category.ActiveNoGuard:
						return GetSkills(pc, c.ActiveSlot).Any(x => x.GuardPierce == (c.Compare == Compare.Equal));
					case Category.ActiveGrid:
						return GetSkills(pc, c.ActiveSlot).Any(x => x.IsGridTarget == (c.Compare == Compare.Equal));
					case Category.Elem: {
						var eq = c.Compare == Compare.Equal;
						if (!c.Elem.HasValue) return eq;
						return GetSkills(pc, c.ActiveSlot).Any(x => (x.Elem == c.Elem.Value) == eq);
					}

					case Category.Buff:
						return GetSkills(pc, c.BuffSlot).Any(s => s.Buffs.Any(b => MatchBuff(c, b)));
					case Category.BuffName:
						return GetSkills(pc, c.BuffSlot).Any(s => s.Buffs.Any(b => {
							if (!MatchBuffTarget(c.BuffTarget, b.Target)) return false;
							if (string.IsNullOrEmpty(c.Name)) return true;
							return c.Compare switch {
								Compare.Equal => b.Name == c.Name,
								Compare.NotEqual => b.Name != c.Name,
								Compare.Exists => b.Name.Contains(c.Name),
								Compare.NotExists => !b.Name.Contains(c.Name),
								_ => false,
							};
						}));
				}
				return false;
			}
			private static bool DoCompare(Compare compare, double value, double v1, double v2) => compare switch {
				Compare.Equal => value == v1,
				Compare.NotEqual => value != v1,
				Compare.Less => value < v1,
				Compare.LessEqual => value <= v1,
				Compare.Bigger => value > v1,
				Compare.BiggerEqual => value >= v1,
				Compare.FromTo => v1 <= value && value <= v2,
				_ => false,
			};
			private static bool MatchBuffTarget(int? cond, int target) => cond switch {
				null => true,
				(int)TARGET_TYPE.OUR => target is (int)TARGET_TYPE.OUR or (int)TARGET_TYPE.OUR_GRID,
				(int)TARGET_TYPE.ENEMY => target is (int)TARGET_TYPE.ENEMY or (int)TARGET_TYPE.ENEMY_GRID,
				_ => cond.Value == target,
			};
			private static bool MatchBuffType(int cond, int type) {
				// Permanent one is hidden from list, merged into limited one
				if (cond == (int)BUFFEFFECT_TYPE.STAGE_CHARCHANGE_LIMITED && type == (int)BUFFEFFECT_TYPE.STAGE_CHARCHANGE_PERMANENT)
					return true;
				return cond == type;
			}
			private static bool MatchBuff(Condition c, BuffInfo b) {
				if (c.BuffClass.HasValue && !b.Class.Contains(c.BuffClass.Value) && !b.Class.Contains((int)ACTOR_CLASS.__MAX__)) return false;
				if (c.BuffRole.HasValue && !b.Role.Contains(c.BuffRole.Value) && !b.Role.Contains((int)ROLE_TYPE.__MAX__)) return false;
				if (c.BuffBody.HasValue && !b.Body.Contains(c.BuffBody.Value) && !b.Body.Contains((int)ACTOR_BODY_TYPE.__MAX__)) return false;
				if (!MatchBuffTarget(c.BuffTarget, b.Target)) return false;
				if (c.BuffTrigger.HasValue && c.BuffTrigger.Value != b.Trigger) return false;
				if (c.BuffAttr.HasValue && c.BuffAttr.Value != b.Attr) return false;
				if (c.BuffErase.HasValue && c.BuffErase.Value != b.Erase) return false;

				return b.Effects.Any(e => {
					if (c.Buff.HasValue && !MatchBuffType(c.Buff.Value, e.Type)) return false;
					if (c.BuffOverlap.HasValue && c.BuffOverlap.Value != e.Overlap) return false;

					if (c.RemoveBuff.HasValue && IsRemoveByType(c.Buff)) {
						if (!TryNumber(e.Value, out var v) || !MatchBuffType(c.RemoveBuff.Value, (int)v)) return false;
					}
					if (c.RemoveAttr.HasValue && IsRemoveByKey(c.Buff)) {
						var target = SingleTon<DataManager>.Instance.GetTableBuffEffect(e.Value);
						if (target == null || target.BuffAttrType != c.RemoveAttr.Value) return false;
					}
					return true;
				});
			}
			public static bool IsRemoveByType(int? buff) => buff is
				(int)BUFFEFFECT_TYPE.STAGE_REMOVE_BUFF_ENUM or
				(int)BUFFEFFECT_TYPE.STAGE_REMOVE_BUFF or
				(int)BUFFEFFECT_TYPE.STAGE_REMOVE_DEBUFF;
			public static bool IsRemoveByKey(int? buff) => buff is (int)BUFFEFFECT_TYPE.STAGE_REMOVE_BUFF_KEY_ALL_ATTRTYPE;
			#endregion

			#region Stat
			private static readonly Dictionary<string, int> LastGrades = new();
			private static int GetLastGrade(Table_PC table) {
				if (LastGrades.TryGetValue(table.Key, out var grade)) return grade;

				grade = table.StartGrade;
				while (true) {
					var promo = SingleTon<DataManager>.Instance.GetTablePCPromotion(table.Key, grade);
					if (promo == null || promo.PromotionGrade <= grade) break;
					grade = promo.PromotionGrade;
				}
				return LastGrades[table.Key] = grade;
			}

			/// <summary>Stat without equipments, enchants and core links</summary>
			private static bool TryGetStat(Condition c, ClientPcInfo pc, out double value) {
				value = 0;

				var table = pc.PCTable;
				if (pc.PCAbilityTable == null) return false;

				var grade = c.StatGrade switch {
					STAT_GRADE_BASE => table.StartGrade,
					STAT_GRADE_LAST => GetLastGrade(table),
					_ => c.StatGrade,
				};
				if (grade < table.StartGrade || grade > GetLastGrade(table)) return false;

				if (!c.IsLevelBasedStat || !TryLevel(c.Level, out var level)) level = 1;

				var attr = new double[2, 17];
				AttrHandler.Instance.UpdateAttrBase(
					ref attr, table, pc.PCAbilityTable, grade, level, string.Empty,
					null, null, null,
					SingleTon<DataManager>.Instance.GetTablePCPromotionBonus(table.Key, grade)
				);

				double Abs(ACTOR_ATTR_TYPE type) => Math.Floor(attr[(int)VALUE_TYPE.ABS, (int)type] + 1e-6); // as displayed in-game
				double Rate(ACTOR_ATTR_TYPE type) => Math.Round(attr[(int)VALUE_TYPE.RATE, (int)type] * 100.0, 2);
				value = c.Stat switch {
					Stat.ATK => Abs(ACTOR_ATTR_TYPE.ATK),
					Stat.DEF => Abs(ACTOR_ATTR_TYPE.DEF),
					Stat.HP => Abs(ACTOR_ATTR_TYPE.HP),
					Stat.ACC => Rate(ACTOR_ATTR_TYPE.APPLY),
					Stat.EVA => Rate(ACTOR_ATTR_TYPE.EVADE),
					Stat.CRI => Rate(ACTOR_ATTR_TYPE.CRI),
					Stat.SPD => Math.Round(attr[(int)VALUE_TYPE.ABS, (int)ACTOR_ATTR_TYPE.TURNSPEED], 2),
					Stat.Res_Fire => Rate(ACTOR_ATTR_TYPE.FIRE_RESIST),
					Stat.Res_Ice => Rate(ACTOR_ATTR_TYPE.ICE_RESIST),
					Stat.Res_Lightning => Rate(ACTOR_ATTR_TYPE.LIGHTNING_RESIST),
					_ => 0,
				};
				return true;
			}
			#endregion

			#region Skill cache
			private class SkillInfo {
				public int Slot; // 1~2: Active, 3~5: Passive
				public bool IsEnemyTarget;
				public bool IsGridTarget;
				public bool GuardPierce;
				public int Elem;
				public BuffInfo[] Buffs;
			}
			private class BuffInfo {
				public string Name;
				public int Target, Attr, Trigger, Erase;
				public int[] Body, Class, Role;
				public (int Type, int Overlap, string Value)[] Effects;
			}

			private static readonly Dictionary<string, SkillInfo[]> SkillCache = new(); // Table_PC.Key -> skills
			private static readonly Regex BuffNameRegex = new(@"^(.+)([：:].+)$", RegexOptions.Compiled);

			public static bool Preparing { get; private set; }
			public static int PrepareDone { get; private set; }
			public static int PrepareTotal { get; private set; }

			private static string[] _BuffNames;
			public static string[] BuffNames => _BuffNames ??= SkillCache.Values
				.SelectMany(x => x)
				.SelectMany(x => x.Buffs)
				.Select(x => x.Name)
				.Where(x => !string.IsNullOrEmpty(x))
				.Distinct()
				.OrderBy(x => x, StringComparer.CurrentCulture)
				.ToArray();

			/// <summary>Skill tables are stored per skill and encrypted, so load them over several frames</summary>
			public static void Prepare(MonoBehaviour host) {
				if (Preparing) return;

				var targets = SingleTon<DataManager>.Instance.GetAllPc()
					.Where(x => x?.PCTable != null && !x.IsModulePc() && !SkillCache.ContainsKey(x.PCTable.Key))
					.Select(x => x.PCTable)
					.GroupBy(x => x.Key)
					.Select(x => x.First())
					.ToArray();
				if (targets.Length == 0) return;

				Preparing = true;
				PrepareDone = 0;
				PrepareTotal = targets.Length;
				host.StartCoroutine(CoPrepare(targets));
			}
			private static IEnumerator CoPrepare(Table_PC[] targets) {
				var sw = Stopwatch.StartNew();
				foreach (var table in targets) {
					GetSkills(table);
					PrepareDone++;

					if (sw.ElapsedMilliseconds >= 12) {
						yield return null;
						sw.Restart();
					}
				}
				Preparing = false;
				Plugin.Logger.LogInfo($"[Symphony::Experimental::AdvSearch] Skill data of {targets.Length} units prepared");
			}

			private static IEnumerable<SkillInfo> GetSkills(ClientPcInfo pc, Slot slot) => GetSkills(pc.PCTable).Where(x => slot switch {
				Slot.AnySlot => true,
				Slot.AnyActive => x.Slot is 1 or 2,
				Slot.Active1 => x.Slot == 1,
				Slot.Active2 => x.Slot == 2,
				Slot.Passive => x.Slot >= 3,
				_ => false,
			});
			private static SkillInfo[] GetSkills(Table_PC table) {
				if (SkillCache.TryGetValue(table.Key, out var skills)) return skills;

				try {
					skills = BuildSkills(table);
				} catch (Exception e) {
					Plugin.Logger.LogWarning($"[Symphony::Experimental::AdvSearch] Failed to load skills of '{table.Key}': {e}");
					skills = [];
				}
				_BuffNames = null;
				return SkillCache[table.Key] = skills;
			}

			private static bool IsValidKey(string key) => !string.IsNullOrEmpty(key) && key != "0";
			private static SkillInfo[] BuildSkills(Table_PC table) {
				var dm = SingleTon<DataManager>.Instance;

				// All skills, including not opened yet and form-changed
				var skills = new Dictionary<string, Table_Skill>();
				void Add(Table_Skill skill) {
					if (skill == null || skills.ContainsKey(skill.Key)) return;
					skills.Add(skill.Key, skill);
					if (IsValidKey(skill.Matching_Skill_FormChange))
						Add(dm.GetTableSkill(skill.Matching_Skill_FormChange));
				}
				foreach (var group in new[] { table.SkillGroupIndex, table.SkillGroupIndex_CH }) {
					if (!IsValidKey(group)) continue;
					foreach (var skill in dm.GetTableSkillGroup(group, int.MaxValue, byte.MaxValue))
						Add(skill);
				}

				var ret = new List<SkillInfo>();
				foreach (var skill in skills.Values) {
					if (skill.SkillSlotType < 1 || skill.SkillSlotType > 5) continue;

					// Do not use DataManager.GetTableSkillLevelClient, it searches linearly and leaves every level in game's table
					var level = dm.BinaryToTableEach<Dictionary<int, object>>(skill.Key, true, "Table_SkillLevel")
						.Values
						.OfType<Table_SkillLevel_Client>()
						.OrderByDescending(x => x.SkillLevel)
						.FirstOrDefault();
					if (level == null) {
						Plugin.Logger.LogDebug($"[Symphony::Experimental::AdvSearch] No level data for skill '{skill.Key}'");
						continue;
					}

					ret.Add(new SkillInfo {
						Slot = skill.SkillSlotType,
						IsEnemyTarget = skill.TargetType is (int)TARGET_TYPE.ENEMY or (int)TARGET_TYPE.ENEMY_GRID or (int)TARGET_TYPE.ENEMY_ALL,
						IsGridTarget = skill.TargetType is (int)TARGET_TYPE.OUR_GRID or (int)TARGET_TYPE.ENEMY_GRID or (int)TARGET_TYPE.ALL_GRID,
						GuardPierce = level.GuardPierce == 1,
						Elem = level.MagicSkillAttrType,
						Buffs = level.ListBuffEffectIndex.Where(x => x != null).Select(BuildBuff).ToArray(),
					});
				}
				return ret.ToArray();
			}
			private static BuffInfo BuildBuff(Table_BuffEffect b) {
				var name = b.Name?.Localize() ?? "";
				return new BuffInfo {
					Name = BuffNameRegex.Replace(name, "$1").Trim(),
					Target = b.BuffEffectTargetType,
					Attr = b.BuffAttrType,
					Trigger = b.BuffEffectTriggerType,
					Erase = b.BuffEffectEraseType,
					Body = b.ApplyActorBodyType?.ToArray() ?? [],
					Class = b.ApplyActorClassType?.ToArray() ?? [],
					Role = b.ApplyActorRoleType?.ToArray() ?? [],
					Effects = new[] {
						(Rate: b.BuffEffectRate1, Type: b.BuffEffectType1, Overlap: b.BuffEffectOverlapType1, Value: b.BuffEffectValue1),
						(Rate: b.BuffEffectRate2, Type: b.BuffEffectType2, Overlap: b.BuffEffectOverlapType2, Value: b.BuffEffectValue2),
						(Rate: b.BuffEffectRate3, Type: b.BuffEffectType3, Overlap: b.BuffEffectOverlapType3, Value: b.BuffEffectValue3),
						(Rate: b.BuffEffectRate4, Type: b.BuffEffectType4, Overlap: b.BuffEffectOverlapType4, Value: b.BuffEffectValue4),
						(Rate: b.BuffEffectRate5, Type: b.BuffEffectType5, Overlap: b.BuffEffectOverlapType5, Value: b.BuffEffectValue5),
					}
						.Where(x => TryNumber(x.Rate, out var rate) && rate > 0) // Game also ignores zero rate, it means unused
						.Select(x => (x.Type, x.Overlap, x.Value ?? ""))
						.ToArray(),
				};
			}
			#endregion

			#region Patch
			private static MonoBehaviour Host;

			public static void Patch(Harmony harmony, MonoBehaviour host) {
				Host = host;

				// Restore list and filters of opened screen when turned off
				Conf.Experimental.Use_AdvSearch.SettingChanged += (_, _) => {
					if (Groups.Length > 0) RefreshPanels();
				};

				// Priority.Last, to overwrite result of SimpleUI's CharacterFilter too
				harmony.Patch(
					AccessTools.Method(typeof(Panel_BasePc), "IsFilerGrade"),
					postfix: new HarmonyMethod(typeof(AdvSearch), nameof(AdvSearch.Patch_IsFilterGrade)) { priority = Priority.Last }
				);
				foreach (var name in new[] { "IsFilterActorClass", "IsFilterRoleType", "IsFilterMatType", "IsFilterBodyType" }) {
					harmony.Patch(
						AccessTools.Method(typeof(Panel_BasePc), name),
						postfix: new HarmonyMethod(typeof(AdvSearch), nameof(AdvSearch.Patch_IsFilterOthers)) { priority = Priority.Last }
					);
				}

				harmony.Patch(
					AccessTools.Method(typeof(Panel_BasePc), nameof(Panel_BasePc.Start)),
					postfix: new HarmonyMethod(typeof(AdvSearch), nameof(AdvSearch.Patch_BasePc_Start))
				);
			}

			private static void Patch_IsFilterGrade(ClientPcInfo pcInfo, ref bool __result) {
				if (Active) __result = Match(pcInfo);
			}
			private static void Patch_IsFilterOthers(ref bool __result) {
				if (Active) __result = true;
			}
			#endregion

			#region In-game UI
			private const int BUTTON_WIDTH = 200;
			private const float BUTTON_MARGIN = 20f;

			private class AttachedUI {
				public Panel_BasePc Panel;
				public UIButton Button;
				public UILabel Label;
				public Color Color; // Original color of button

				public GameObject Filter; // Original filters, without sort buttons
				public GameObject Notice; // Displayed instead of filters
			}
			private static readonly List<AttachedUI> Attached = new();

			private static void Patch_BasePc_Start(Panel_BasePc __instance) {
				if (!Conf.Experimental.Use_AdvSearch.Value) return;

				var input = __instance.XGetFieldValue<UIInput>("_inputSearch");
				var source = input == null ? null : input.transform.Find("BtnSearch");
				if (source == null) {
					Plugin.Logger.LogWarning($"[Symphony::Experimental::AdvSearch] Cannot find search button from {__instance.GetType().Name}");
					return;
				}

				// Child of input, to follow position and visibility of it
				var go = GameObject.Instantiate(source.gameObject, input.transform);
				go.name = "BtnAdvSearch";
				go.SetActive(true);
				foreach (var loc in go.GetComponentsInChildren<UILocalize>(true))
					DestroyImmediate(loc);

				var btn = go.GetComponent<UIButton>();
				var sp = go.GetComponent<UISprite>();
				var lbl = go.GetComponentInChildren<UILabel>(true);
				if (btn == null || sp == null || lbl == null) {
					Plugin.Logger.LogWarning("[Symphony::Experimental::AdvSearch] Cannot get component from cloned button");
					Destroy(go);
					return;
				}

				var labelPadding = sp.width - lbl.width;
				sp.width = BUTTON_WIDTH;
				lbl.width = BUTTON_WIDTH - labelPadding;

				var inputWidth = input.TryGetComponent<UIWidget>(out var widget) ? widget.width : 300;
				go.transform.localPosition = new Vector3(-(inputWidth / 2f + BUTTON_MARGIN + BUTTON_WIDTH / 2f), source.localPosition.y, 0f);

				if (__instance is Panel_AideInventory) { // Notice text is placed at left of input, do not overlap
					var tip = __instance.GetComponentsInChildren<UILabel>(true)
						.FirstOrDefault(x => x.name == "Tiplbl" && x.transform.parent.name == "Anchor_TopCenter");
					if (tip != null) {
						tip.overflowMethod = UILabel.Overflow.ShrinkContent;
						tip.width = Mathf.Min(tip.width, 660);
					}
				}

				btn.onClick.Clear();
				btn.onClick.Add(new(() => OpenPanel(__instance)));

				var ui = new AttachedUI { Panel = __instance, Button = btn, Label = lbl, Color = sp.color };
				Attached.RemoveAll(x => x.Panel == null || x.Button == null);
				Attached.Add(ui);
				UpdateUI(ui);
				Host.StartCoroutine(CoAttachNotice(ui));
			}
			private static IEnumerator CoAttachNotice(AttachedUI ui) {
				// Filters should not be hidden until toggles are started and SimpleUI's CharacterFilter is built
				yield return null;
				yield return null;
				if (ui.Panel == null) yield break;

				var toggle = ui.Panel.XGetFieldValue<UIToggle[]>("_toggleGrade")?.FirstOrDefault();
				var filter = toggle == null ? null : toggle.transform;
				while (filter != null && filter.name != "Filter") filter = filter.parent;

				// CharacterFilter may have moved Filter into its ScrollView
				var folder = filter;
				while (folder != null && folder.name != "FilterFolder") folder = folder.parent;

				var anchor = folder == null ? null : folder.Find("AnchorSortBtn");
				var title = toggle == null ? null : toggle.transform.parent.Find("TitleLb");
				if (anchor == null || title == null) {
					Plugin.Logger.LogWarning($"[Symphony::Experimental::AdvSearch] Cannot find filters from {ui.Panel.GetType().Name}");
					yield break;
				}

				// Child of sort button's anchor, to be placed at center of the column, below of the separator
				var go = GameObject.Instantiate(title.gameObject, anchor, false);
				go.name = "AdvSearchNotice";
				foreach (var loc in go.GetComponentsInChildren<UILocalize>(true))
					DestroyImmediate(loc);

				var lbl = go.GetComponent<UILabel>();
				lbl.SetAnchor((Transform)null);
				lbl.pivot = UIWidget.Pivot.Center;
				lbl.alignment = NGUIText.Alignment.Center;
				lbl.overflowMethod = UILabel.Overflow.ShrinkContent;
				lbl.width = 280;
				lbl.height = 40;
				lbl.text = "상세 검색 사용중";
				go.transform.localPosition = new Vector3(0f, -180f, 0f);
				go.SetActive(false);

				ui.Filter = filter.gameObject;
				ui.Notice = go;
				UpdateUI(ui);
			}
			private static void UpdateUI(AttachedUI ui) {
				ui.Label.text = Active ? $"상세 검색 ({Applied.Length})" : "상세 검색";
				ui.Button.defaultColor = Active ? new Color(0.45f, 0.9f, 0.45f) : ui.Color;
				ui.Button.UpdateColor(true);

				if (ui.Filter == null || ui.Notice == null) return;
				ui.Notice.SetActive(Active);
				if (ui.Filter.activeSelf == Active) {
					ui.Filter.SetActive(!Active);

					// Bounds of CharacterFilter's ScrollView might be calculated while filters are hidden
					if (!Active) {
						var sv = ui.Filter.GetComponentInParent<UIScrollView>();
						if (sv != null && sv.name == "Symphony_FilterScroll") sv.ResetPosition();
					}
				}
			}

			private static void OpenPanel(Panel_BasePc owner) {
				if (!Conf.Experimental.Use_AdvSearch.Value) return;
				if (UIManager.Instance == null || UIManager.Instance.GetPanel<SearchPanel>() != null) return;

				Prepare(Host);
				UIManager.Instance.AddPanel(new SearchPanel(Host, owner));
			}
			#endregion

			#region Panel
			private class SearchPanel : UIPanelBase {
				#region Texts
				private class Option {
					public int? Value;
					public string Text;
					public bool IsHeader;

					public Option(int? value, string text, bool isHeader = false) {
						this.Value = value;
						this.Text = text;
						this.IsHeader = isHeader;
					}
				}
				// Static fields below should be in this class, not in AdvSearch.
				// AdvSearch is initialized on startup, localization of game is not ready at that time.

				/// <summary>Text from game's localization, keys are same as what the game uses</summary>
				private static string Loc(string key, string fallback) {
					var text = Localization.Get(key, false);
					return string.IsNullOrEmpty(text) || text == key ? fallback : text;
				}
				private static readonly string Text_Reset = Loc("1243", "초기화");
				private static readonly string Text_Close = Loc("88", "닫기");

				private static Option[] Options(params (int? value, string text)[] list) => list.Select(x => new Option(x.value, x.text)).ToArray();
				private static Option[] WithAny(string text, Option[] list) => [new Option(null, text), .. list];

				private static readonly Option[] Options_Category = Options(
					((int)Category.Rarity, Loc("664", "등급")),
					((int)Category.Class, "유형"),
					((int)Category.Role, "역할"),
					((int)Category.Body, "신체"),
					((int)Category.Stat, "스탯"),
					((int)Category.ActiveTarget, "스킬 대상"),
					((int)Category.ActiveNoGuard, "보호 무시"),
					((int)Category.ActiveGrid, "그리드 지정"),
					((int)Category.Elem, "공격 속성"),
					((int)Category.Buff, "버프 보유"),
					((int)Category.BuffName, "버프 보유 (이름)")
				);
				private static readonly Option[] Options_Compare = Options(
					((int)Compare.Equal, "="),
					((int)Compare.NotEqual, "≠"),
					((int)Compare.Less, "<"),
					((int)Compare.LessEqual, "≤"),
					((int)Compare.Bigger, ">"),
					((int)Compare.BiggerEqual, "≥"),
					((int)Compare.FromTo, "A ~ B"),
					((int)Compare.Exists, "포함"),
					((int)Compare.NotExists, "포함 안함")
				);
				private static readonly Option[] Options_Grade = Options((2, Loc("1214", "B")), (3, Loc("1213", "A")), (4, Loc("1212", "S")), (5, Loc("1211", "SS")));
				private static readonly Option[] Options_Class = Options(
					((int)ACTOR_CLASS.TROOPER, StringHelper.GetClassType(ACTOR_CLASS.TROOPER)),
					((int)ACTOR_CLASS.MOBILITY, StringHelper.GetClassType(ACTOR_CLASS.MOBILITY)),
					((int)ACTOR_CLASS.ARMORED, StringHelper.GetClassType(ACTOR_CLASS.ARMORED))
				);
				private static readonly Option[] Options_Role = Options(
					((int)ROLE_TYPE.NUKER, StringHelper.GetRoleType(ROLE_TYPE.NUKER)),
					((int)ROLE_TYPE.TANKER, StringHelper.GetRoleType(ROLE_TYPE.TANKER)),
					((int)ROLE_TYPE.SUPPORTER, StringHelper.GetRoleType(ROLE_TYPE.SUPPORTER))
				);
				private static readonly Option[] Options_Body = Options(
					((int)ACTOR_BODY_TYPE.ANDROID, StringHelper.GetActorBodyType(ACTOR_BODY_TYPE.ANDROID)),
					((int)ACTOR_BODY_TYPE.ROBOT, Loc("426", "AGS")) // GetActorBodyType returns "메카닉"
				);
				private static readonly Option[] Options_StatGrade = [
					new(STAT_GRADE_BASE, "기본"),
					new(STAT_GRADE_LAST, "최대"),
					.. Options_Grade,
				];
				private static readonly Option[] Options_Stat = Options(
					((int)Stat.ATK, Loc("60", "공격력")),
					((int)Stat.DEF, Loc("58", "방어력")),
					((int)Stat.HP, Loc("134", "HP")),
					((int)Stat.ACC, Loc("56", "적중률")),
					((int)Stat.EVA, Loc("55", "회피율")),
					((int)Stat.CRI, Loc("133", "치명타")),
					((int)Stat.SPD, Loc("284", "행동력")),
					((int)Stat.Res_Fire, "화염 저항"),
					((int)Stat.Res_Ice, "냉기 저항"),
					((int)Stat.Res_Lightning, "전기 저항")
				);
				private static readonly Option[] Options_ActiveSlot = Options(
					((int)Slot.AnyActive, "아무 액티브"),
					((int)Slot.Active1, "액티브 1"),
					((int)Slot.Active2, "액티브 2")
				);
				private static readonly Option[] Options_BuffSlot = [
					new((int)Slot.AnySlot, "아무 슬롯"),
					.. Options_ActiveSlot,
					new((int)Slot.Passive, Loc("417", "패시브")),
				];
				private static readonly Option[] Options_SkillTarget = Options(
					(null, "아무 대상에게"),
					((int)TARGET_TYPE.OUR, "아군 대상"),
					((int)TARGET_TYPE.ENEMY, "적 대상")
				);
				private static readonly Option[] Options_BuffTarget = Options(
					(null, "아무 대상에게"),
					((int)TARGET_TYPE.SELF, "본인 대상"),
					((int)TARGET_TYPE.OUR, "아군 대상"),
					((int)TARGET_TYPE.ENEMY, "적 대상")
				);
				private static readonly Option[] Options_Elem = Options(
					(null, "아무 속성"),
					((int)SKILL_ATTR.NONE, "물리"),
					((int)SKILL_ATTR.FIRE, "화염"),
					((int)SKILL_ATTR.ICE, "냉기"),
					((int)SKILL_ATTR.LIGHTNING, "전기")
				);
				private static readonly Option[] Options_BuffClass = WithAny("아무 유형", Options_Class);
				private static readonly Option[] Options_BuffRole = WithAny("아무 역할", Options_Role);
				private static readonly Option[] Options_BuffBody = WithAny("아무 신체", Options_Body);
				private static readonly Option[] Options_BuffAttr = Options(
					(null, "아무 효과"),
					((int)BUFF_ATTR_TYPE.BUFF, Loc("2000487", "강화 효과")),
					((int)BUFF_ATTR_TYPE.DEBUFF, Loc("2000488", "해로운 효과")),
					((int)BUFF_ATTR_TYPE.ETC, Loc("2000489", "일반 효과"))
				);
				private static readonly Option[] Options_BuffOverlap = Options(
					(null, "아무 중첩"),
					(0, "즉발"),
					(1, "재생성"),
					(2, "연장"),
					(3, "단일"),
					(4, "갱신")
				);
				private static readonly Option[] Options_BuffErase = Options(
					(null, "아무 제거"),
					((int)BUFFEFFECT_ERASE_TYPE.ROUND, "라운드 후 삭제"),
					((int)BUFFEFFECT_ERASE_TYPE.COUNT, "조건 횟수"),
					((int)BUFFEFFECT_ERASE_TYPE.TRIGGER, "조건 후 삭제"),
					((int)BUFFEFFECT_ERASE_TYPE.PERMANENT, Loc("421", "영구")),
					((int)BUFFEFFECT_ERASE_TYPE.PRESERVE, Loc("963", "보존"))
				);
				private static readonly Option[] Options_BuffTrigger = Options(
					(null, "아무 조건"),
					((int)BUFFEFFECT_TRIGGER_TYPE.ALWAYS, "조건 없음"),
					((int)BUFFEFFECT_TRIGGER_TYPE.COMBAT_START, "전투 시작 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.ROUND_START, "매 라운드"),
					((int)BUFFEFFECT_TRIGGER_TYPE.AFTER_WAVE, "전투 종료 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.WAIT, "대기 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.MOVE, "이동 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.USE_SKILL, "스킬 사용 후"),
					((int)BUFFEFFECT_TRIGGER_TYPE.USE_ACTIVE_SKILL_1, "1번 액티브 스킬 사용 후"),
					((int)BUFFEFFECT_TRIGGER_TYPE.USE_ACTIVE_SKILL_2, "2번 액티브 스킬 사용 후"),
					((int)BUFFEFFECT_TRIGGER_TYPE.ON_ATTACK, "공격 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.ATTACK_SUCCESS, "공격 적중 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.ATTACK_SUCCESS_ACTIVESKILL, "액티브 스킬 적중 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.ATTACK_SUCCESS_PASSIVE, "패시브 스킬 적중 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.ATTACK_SUCCESS_SKILL_ALLY, "아군 공격 적중 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.ATTACK_FAIL, "액티브 스킬 사용 실패 후"),
					((int)BUFFEFFECT_TRIGGER_TYPE.ATTACK_FAIL_PASSIVE, "스킬 적중 실패 후"),
					((int)BUFFEFFECT_TRIGGER_TYPE.ON_CRITICAL_HIT, "치명타 성공 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.IF_ENEMYKILL, "적 직접 처치 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.IF_ENEMYKILL_PASSIVE, "적 처치 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.IF_ENEMYKILL_AND_IF_COUNTERKILL, "적 처치 기여 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.AFTER_COUNTER, "반격 후"),
					((int)BUFFEFFECT_TRIGGER_TYPE.AFTER_SUPPORT_ATTACK_PASSIVE, "공격 지원 후"),
					((int)BUFFEFFECT_TRIGGER_TYPE.AFTER_TOGETHER_ATTACK_PASSIVE, "협동 공격 후"),
					((int)BUFFEFFECT_TRIGGER_TYPE.ATTACKED, "공격 받을 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.ATTACKED_ACTIVESKILL, "액티브 스킬로 공격 받을 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.ON_EVADE, "회피 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.ON_EVADE_ACTIVESKILL, "액티브 스킬 회피 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.BEATEN, "피격 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.AFTER_ATTACKED, "피격 후"),
					((int)BUFFEFFECT_TRIGGER_TYPE.BEATEN_ACTIVESKILL, "액티브 스킬로 피격 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.BEATEN_ACTIVE_SKILL_KEY, "특정 스킬로 피격 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.BEATEN_PHY, "물리 속성 피격 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.BEATEN_FIRE, "화염 속성 피격 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.BEATEN_ICE, "냉기 속성 피격 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.BEATEN_LIGHTNING, "전기 속성 피격 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.BEATEN_ALLY, "아군 피격 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.BEATEN_ACTIVESKILL_ALLY, "아군이 액티브 스킬로 피격 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.BEATEN_PHY_ALLY, "아군이 물리 속성으로 피격 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.BEATEN_FIRE_ALLY, "아군이 화염 속성으로 피격 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.BEATEN_ICE_ALLY, "아군이 냉기 속성으로 피격 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.BEATEN_LIGHTNING_ALLY, "아군이 전기 속성으로 피격 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.HP_DOWN, "체력이 XX 이하일 때"),
					((int)BUFFEFFECT_TRIGGER_TYPE.HP_UP, "체력이 XX 이상일 때"),
					((int)BUFFEFFECT_TRIGGER_TYPE.HAVE_LESS_HP, "체력이 XX 미만일 때"),
					((int)BUFFEFFECT_TRIGGER_TYPE.HAVE_MORE_HP, "체력이 XX 초과일 때"),
					((int)BUFFEFFECT_TRIGGER_TYPE.AT_FRONT_ROW, "전열일 때"),
					((int)BUFFEFFECT_TRIGGER_TYPE.AT_MID_ROW, "중열일 때"),
					((int)BUFFEFFECT_TRIGGER_TYPE.AT_BACK_ROW, "후열일 때"),
					((int)BUFFEFFECT_TRIGGER_TYPE.FRIENDLY, "아군 중에 XX이(가) 존재할 때"),
					((int)BUFFEFFECT_TRIGGER_TYPE.ENEMY, "적 중에 XX이(가) 존재할 때"),
					((int)BUFFEFFECT_TRIGGER_TYPE.DEATH, "사망 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.FRIENDLY_DEATH, "아군 사망 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.ENEMY_DEATH, "적 사망 시"),
					((int)BUFFEFFECT_TRIGGER_TYPE.IF_RESURRECT, "전투 속행 발동 시")
				);

				private static readonly HashSet<int> ExcludedBuffTypes = [
					(int)BUFFEFFECT_TYPE.STAGE_THORNS_RATIO,
					(int)BUFFEFFECT_TYPE.STAGE_REFLECTPHYSICS_VALUE,
					(int)BUFFEFFECT_TYPE.STAGE_REFLECTFIRE_VALUE,
					(int)BUFFEFFECT_TYPE.STAGE_REFLECTICE_VALUE,
					(int)BUFFEFFECT_TYPE.STAGE_REFLECTLIGHTNIG_VALUE,
					(int)BUFFEFFECT_TYPE.STAGE_BLOCK_GRID,
					(int)BUFFEFFECT_TYPE.STAGE_SHIELD_RATIO_LIMITED,
					(int)BUFFEFFECT_TYPE.STAGE_SHIELD_VALUE_LIMITED,
					(int)BUFFEFFECT_TYPE.STAGE_CHARCHANGE_PERMANENT, // Merged into STAGE_CHARCHANGE_LIMITED
					(int)BUFFEFFECT_TYPE.STAGE_LOCKON01_TIME,
					(int)BUFFEFFECT_TYPE.STAGE_ADDDAMAGE_VALUE,
					(int)BUFFEFFECT_TYPE.STAGE_AGRO_VALUE,
					(int)BUFFEFFECT_TYPE.STAGE_GRID_CHANGE,
					(int)BUFFEFFECT_TYPE.STAGE_ANALYZE,
					(int)BUFFEFFECT_TYPE.PROVOKE_ATTACKER,
					(int)BUFFEFFECT_TYPE.DAMAGE_RECOVER_THISROUND,
					(int)BUFFEFFECT_TYPE.SAME_SKILL_HIT_DAMAGE_REDUCE,
					(int)BUFFEFFECT_TYPE.ADD_ROLE_TYPE,
					(int)BUFFEFFECT_TYPE.WIDE_DAMAGE_RATIO,
				];
				private static readonly Dictionary<int, string> BuffTypeNames = new() {
					[14] = "화염 저항",
					[15] = "화염 저항(%)",
					[16] = "냉기 저항",
					[17] = "냉기 저항(%)",
					[18] = "전기 저항",
					[19] = "전기 저항(%)",
					[116] = "화염 저항 하한",
					[117] = "냉기 저항 하한",
					[118] = "전기 저항 하한",
					[119] = "화염 저항 고정",
					[120] = "냉기 저항 고정",
					[121] = "전기 저항 고정",
					[122] = "화염 저항 반전",
					[123] = "냉기 저항 반전",
					[124] = "전기 저항 반전",
					[20] = "AP 증감",
					[21] = "AP 변경",
					[90] = "효과 저항 감소",
					[91] = "효과 저항",
					[92] = "효과 발동",
					[77] = "공격 지원",
					[94] = "방어막 / 피해 감소 무시",
					[102] = "액티브 1로 협동 공격",
					[103] = "액티브 2로 협동 공격",
					[106] = "스킬 위력",
					[109] = "대상이 적을수록 피해량",
					[60] = "대경장 피해량",
					[61] = "대중장 피해량",
					[62] = "대기동 피해량",
					[57] = "방어 관통",
					[58] = "방어 관통(%)",
					[111] = "자신의 회피 비례 스킬 위력",
					[112] = "대상의 회피 비례 받는 스킬 위력 감소",
					[113] = "자신의 방어력 비례 스킬 위력",
					[114] = "대상의 방어력 비례 공격자 치명타 감소",
					[115] = "버퍼의 공격력 비례 공격력",
					[129] = "자신의 HP 비례 방어 관통 저항",
					[65] = "물리 지속 피해",
					[66] = "화염 지속 피해",
					[67] = "냉기 지속 피해",
					[68] = "전기 지속 피해",
					[39] = "추가 물리 피해(%)",
					[40] = "추가 물리 피해",
					[41] = "추가 화염 피해(%)",
					[42] = "추가 화염 피해",
					[43] = "추가 냉기 피해(%)",
					[44] = "추가 냉기 피해",
					[45] = "추가 전기 피해(%)",
					[46] = "추가 전기 피해",
					[70] = "공격력 비례 지속 물리 피해",
					[71] = "공격력 비례 지속 화염 피해",
					[72] = "공격력 비례 지속 냉기 피해",
					[73] = "공격력 비례 지속 전기 피해",
					[80] = "자신의 HP 반비례 피해량",
					[81] = "대상의 HP 반비례 피해량",
					[83] = "물리 피해량(%)",
					[84] = "화염 피해량(%)",
					[85] = "냉기 피해량(%)",
					[86] = "전기 피해량(%)",
					[29] = "물리 피해로 반격",
					[30] = "화염 피해로 반격",
					[31] = "냉기 피해로 반격",
					[32] = "전기 피해로 반격",
					[130] = "보호 무시 활성",
					[131] = "보호 무시 비활성",
					[50] = "행 보호",
					[75] = "열 보호",
					[76] = "지정 대상 보호",
					[101] = "효과 면역",
					[110] = "광역 피해 분산",
					[126] = "강화 해제 저항",
					[33] = "피해 무효화",
					[34] = "피해 최소화",
					[82] = "HP로 전투 속행",
					[98] = "HP(%)로 전투 속행",
					[55] = "사거리",
					[107] = "액티브 1 사거리",
					[108] = "액티브 2 사거리",
					[52] = "밀기",
					[53] = "당기기",
					[22] = "행동 불능",
					[23] = "정찰",
					[54] = "다음 공격 치명타",
					[69] = "특정 분류 효과 해제",
					[74] = "도발",
					[78] = "이동 불가",
					[79] = "스킬 사용 불가",
					[87] = "표식 지정",
					[88] = "특정 분류 강화 효과 해제",
					[89] = "특정 분류 해로운 효과 해제",
					[93] = "소환물 제거",
					[97] = "특정 유형 효과 해제",
					[99] = "모든 강화 효과 해제",
					[100] = "모든 해로운 효과 해제",
					[125] = "강화 불가",
					[127] = "최대 행동 횟수",
					[134] = "액티브 1 사용 불가",
					[135] = "액티브 2 사용 불가",
					[136] = "패시브 사용 불가",
					[138] = "광역 스킬 위력",
					[139] = "광역 피해량",
					[141] = "적응형 속성 피해",
				};

				private static string GetBuffTypeName(int type) {
					if (BuffTypeNames.TryGetValue(type, out var text)) return text;

					// Game has names for each type too, but most of them are developer-like description
					var key = $"Buff_Category_Name_{(BUFFEFFECT_TYPE)type}";
					text = key.Localize();
					return string.IsNullOrWhiteSpace(text) || text == key ? null : text.Trim();
				}

				private static Option[] _Options_Buff;
				private static Option[] Options_Buff {
					get {
						if (_Options_Buff != null) return _Options_Buff;

						var ret = new List<Option> { new(null, "아무 버프") };
						var groups = SingleTon<DataManager>.Instance.GetTableBuffGroupCategoryList()
							.Select(x => (
								name: x.Buff_Group_Name.Localize(),
								types: x.BUFFEFFECT_TYPE.Where(t => !ExcludedBuffTypes.Contains(t)).ToArray()
							))
							.Where(x => x.types.Length > 0)
							.OrderBy(x => x.types[0]);
						foreach (var (name, types) in groups) {
							if (types.Length == 1) {
								ret.Add(new(types[0], name));
								continue;
							}

							ret.Add(new(null, name, true));
							ret.AddRange(types.Select(t => new Option(
								t,
								GetBuffTypeName(t) ?? $"{name} ({(BUFFEFFECT_TYPE)t})"
							)));
						}
						return _Options_Buff = ret.ToArray();
					}
				}
				#endregion

				private const int WINDOW_ID = 0x53410001;
				private const int DROPDOWN_ID = 0x53410002;

				private const float LINE = 20f;
				private const float GAP = 4f;
				private const float ROW_GAP = 12f;
				private const float LOGIC_WIDTH = 56f;

				private static readonly Color Color_Danger = Color.HSVToRGB(0f, 0.6f, 0.6f);
				private static readonly Color Color_DangerHover = Color.HSVToRGB(0f, 0.7f, 0.7f);
				private static readonly Color Color_DangerActive = Color.HSVToRGB(0f, 0.8f, 0.8f);
				private static readonly Color Color_Row = new(1f, 1f, 1f, 0.05f);
				private static readonly Color Color_PopupBG = new(0.1f, 0.1f, 0.1f, 1f);

				private class Dropdown {
					public Rect rc; // Screen space
					public Option[] options;
					public Action<Option> onSelect;
					public string search = "";
					public Vector2 scroll = Vector2.zero;
				}

				private readonly Panel_BasePc owner;
				private readonly List<Condition> draft;

				private Rect rcWindow;
				private Vector2 scroll = Vector2.zero;
				private float contentHeight = 0f;
				private Dropdown dropdown = null;
				private bool applyPending = false;
				private string error = "";

				/// <summary>Area that blocks game input</summary>
				public override Rect rc {
					get => this.dropdown != null ? new Rect(0, 0, Screen.width, Screen.height) : this.rcWindow;
					set => this.rcWindow = value;
				}

				public SearchPanel(MonoBehaviour instance, Panel_BasePc owner) : base(instance) {
					this.owner = owner;
					this.draft = Applied.Select(x => x.Clone()).ToList();

					var w = Mathf.Min(Screen.width - 20, 860);
					var h = Mathf.Min(Screen.height - 20, 560);
					this.rcWindow = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
				}

				private void Close() => UIManager.Instance.ReserveRemovePanel(this as UIPanelBase);

				public override void Update() {
					// Game screen has been closed or feature has been turned off
					if (this.owner == null || !this.owner.gameObject.activeInHierarchy || !Conf.Experimental.Use_AdvSearch.Value) {
						this.Close();
						return;
					}

					if (this.applyPending && !Preparing) {
						this.applyPending = false;
						AdvSearch.Apply(this.draft);
						this.Close();
					}
				}

				public override void OnGUI() {
					this.rcWindow = GUIX.Window(WINDOW_ID, this.rcWindow, this.PanelContent, "Symphony | 전투원 상세 검색");

					if (this.dropdown != null) // Cover whole screen to catch clicks outside of list
						GUI.ModalWindow(DROPDOWN_ID, new Rect(0, 0, Screen.width, Screen.height), this.DropdownContent, "", GUIStyle.none);
				}

				private void PanelContent(int id) {
					var w = this.rcWindow.width - 2;
					var h = this.rcWindow.height - 18 - 2;

					var rcList = new Rect(4, 4, w - 8, h - 8 - 28);
					var rcView = new Rect(0, 0, rcList.width - 16, Mathf.Max(rcList.height, this.contentHeight));
					this.scroll = GUIX.ScrollView(rcList, this.scroll, rcView, false, true, () => this.DrawConditions(rcView.width));
					this.scroll.y = Mathf.Clamp(this.scroll.y, 0f, rcView.height - rcList.height);

					var y = h - 4 - 22;
					if (GUIX.Button(new Rect(4, y, 100, 22), "새 조건 추가"))
						this.draft.Add(new Condition());

					var message = this.applyPending || Preparing
						? $"스킬 정보 준비 중... ({PrepareDone} / {PrepareTotal})"
						: this.error;
					GUIX.Label(new Rect(112, y, w - 112 - 280, 22), message, this.applyPending || Preparing ? Color.yellow : Color.red);

					if (GUIX.Button(new Rect(w - 4 - 80 - 4 - 80 - 4 - 80, y, 80, 22), "적용"))
						this.RequestApply();
					if (GUIX.Button(new Rect(w - 4 - 80 - 4 - 80, y, 80, 22), Text_Reset)) {
						this.draft.Clear();
						this.error = "";
						this.applyPending = false;
						AdvSearch.Apply([]);
					}
					if (GUIX.Button(new Rect(w - 4 - 80, y, 80, 22), Text_Close, Color_Danger, Color_DangerHover, Color_DangerActive))
						this.Close();
				}
				private void RequestApply() {
					if (this.draft.Any(x => !x.IsValid())) {
						this.error = "스탯 조건에 올바른 숫자를 입력해 주세요. (레벨은 1 ~ 120)";
						return;
					}

					this.error = "";
					if (this.draft.Any(x => x.RequiresSkill)) Prepare(this.instance);
					this.applyPending = true; // Will be applied on Update
				}

				#region Conditions
				private void DrawConditions(float width) {
					if (this.draft.Count == 0) {
						GUIX.Label(new Rect(0, 8, width, 20), "추가된 조건 없음", Color.gray, alignment: TextAnchor.MiddleCenter);
						this.contentHeight = 36f;
						return;
					}

					Condition remove = null;
					var y = 4f;
					for (var i = 0; i < this.draft.Count; i++) {
						var c = this.draft[i];
						var rowHeight = c.Height;
						GUIX.Fill(new Rect(LOGIC_WIDTH, y, width - LOGIC_WIDTH, rowHeight), Color_Row);

						if (i + 1 < this.draft.Count) {
							var next = this.draft[i + 1];
							var top = y + rowHeight / 2f;
							var bottom = y + rowHeight + ROW_GAP + next.Height / 2f;
							var middle = y + rowHeight + ROW_GAP / 2f;

							if (c.And) { // Bracket for AND group
								GUIX.Fill(new Rect(LOGIC_WIDTH - 6, top, 2, bottom - top), GUIX.Colors.Checkmark);
								GUIX.Fill(new Rect(LOGIC_WIDTH - 6, top, 6, 2), GUIX.Colors.Checkmark);
								GUIX.Fill(new Rect(LOGIC_WIDTH - 6, bottom - 2, 6, 2), GUIX.Colors.Checkmark);
							}
							if (GUIX.Button(new Rect(2, middle - 10, 44, 20), c.And ? "AND" : "OR", c.And ? GUIX.Colors.ButtonActive : null))
								c.And = !c.And;
						}

						if (GUIX.Button(new Rect(width - 24, y + 2, LINE, LINE), "X", Color_Danger, Color_DangerHover, Color_DangerActive))
							remove = c;

						c.Height = this.DrawCondition(c, new Rect(LOGIC_WIDTH + 4, y + 2, width - LOGIC_WIDTH - 4 - 28, 0)) + 4;
						y += rowHeight + ROW_GAP;
					}
					this.contentHeight = y;

					if (remove != null) this.draft.Remove(remove);
				}

				/// <summary>Draws elements from left to right with wrapping, returns height</summary>
				private float DrawCondition(Condition c, Rect area) {
					var x = area.xMin;
					var y = area.yMin;

					Rect Next(float width) {
						if (x > area.xMin && x + width > area.xMax) {
							x = area.xMin;
							y += LINE + GAP;
						}
						var ret = new Rect(x, y, width, LINE);
						x += width + GAP;
						return ret;
					}
					void Text(string text) => GUIX.Label(Next(GUIX.Label(text).x + 4), text);
					void Select(Option[] options, int? value, Action<int?> onSelect, string display = null) {
						var text = display ?? options.FirstOrDefault(o => !o.IsHeader && o.Value == value)?.Text ?? "?";
						this.DropdownButton(Next(GUIX.Label(text).x + 28), text, options, o => onSelect(o.Value));
					}
					string Number(string text, bool valid, float width = 70f) {
						var rc = Next(width);
						var ret = GUIX.TextField(rc, text);
						if (!valid) GUIX.Fill(new Rect(rc.xMin, rc.yMax - 2, rc.width, 2), Color.red);
						return ret;
					}

					Select(Options_Category, (int)c.Category, v => {
						c.Category = (Category)v.Value;
						var compares = GetCompares(c.Category);
						if (compares.Length > 0 && !compares.Contains(c.Compare)) c.Compare = compares[0];
					});

					#region Before compare
					switch (c.Category) {
						case Category.Rarity:
							if (c.Compare == Compare.FromTo)
								Select(Options_Grade, c.Grade1, v => c.Grade1 = v.Value);
							break;
						case Category.Stat:
							Text("승급");
							Select(Options_StatGrade, c.StatGrade, v => c.StatGrade = v.Value);
							if (c.IsLevelBasedStat) {
								Text("Lv.");
								c.Level = Number(c.Level, TryLevel(c.Level, out _), 40f);
							}
							Select(Options_Stat, (int)c.Stat, v => c.Stat = (Stat)v.Value);
							if (c.Compare == Compare.FromTo)
								c.Value1 = Number(c.Value1, TryNumber(c.Value1, out _));
							break;
						case Category.ActiveTarget:
						case Category.ActiveNoGuard:
						case Category.ActiveGrid:
						case Category.Elem:
							Select(Options_ActiveSlot, (int)c.ActiveSlot, v => c.ActiveSlot = (Slot)v.Value);
							break;
						case Category.BuffName:
							Select(Options_BuffSlot, (int)c.BuffSlot, v => c.BuffSlot = (Slot)v.Value);
							Select(Options_BuffTarget, c.BuffTarget, v => c.BuffTarget = v);
							Text("버프 이름");
							break;
					}
					#endregion

					#region Compare
					var compareList = GetCompares(c.Category);
					if (compareList.Length > 0) {
						Select(
							Options_Compare.Where(o => compareList.Contains((Compare)o.Value.Value)).ToArray(),
							(int)c.Compare,
							v => c.Compare = (Compare)v.Value,
							c.Compare == Compare.FromTo ? "~" : null
						);
					}
					#endregion

					#region After compare
					switch (c.Category) {
						case Category.Rarity:
							if (c.Compare == Compare.FromTo)
								Select(Options_Grade, c.Grade2, v => c.Grade2 = v.Value);
							else
								Select(Options_Grade, c.Grade1, v => c.Grade1 = v.Value);
							break;
						case Category.Class:
							Select(Options_Class, c.Class, v => c.Class = v.Value);
							break;
						case Category.Role:
							Select(Options_Role, c.Role, v => c.Role = v.Value);
							break;
						case Category.Body:
							Select(Options_Body, c.Body, v => c.Body = v.Value);
							break;
						case Category.Stat:
							if (c.Compare == Compare.FromTo)
								c.Value2 = Number(c.Value2, TryNumber(c.Value2, out _));
							else
								c.Value1 = Number(c.Value1, TryNumber(c.Value1, out _));
							break;
						case Category.ActiveTarget:
							Select(Options_SkillTarget, c.SkillTarget, v => c.SkillTarget = v);
							break;
						case Category.ActiveNoGuard:
							Text("보호 무시");
							break;
						case Category.ActiveGrid:
							Text("그리드 지정");
							break;
						case Category.Elem:
							Select(Options_Elem, c.Elem, v => c.Elem = v);
							break;
						case Category.Buff:
							Select(Options_BuffSlot, (int)c.BuffSlot, v => c.BuffSlot = (Slot)v.Value);
							Select(Options_BuffClass, c.BuffClass, v => c.BuffClass = v);
							Select(Options_BuffRole, c.BuffRole, v => c.BuffRole = v);
							Select(Options_BuffBody, c.BuffBody, v => c.BuffBody = v);
							Select(Options_BuffTarget, c.BuffTarget, v => c.BuffTarget = v);
							Select(Options_BuffTrigger, c.BuffTrigger, v => c.BuffTrigger = v);
							Select(Options_BuffAttr, c.BuffAttr, v => c.BuffAttr = v);
							Select(Options_BuffOverlap, c.BuffOverlap, v => c.BuffOverlap = v);
							Select(Options_BuffErase, c.BuffErase, v => c.BuffErase = v);
							Select(Options_Buff, c.Buff, v => c.Buff = v);
							if (IsRemoveByType(c.Buff)) {
								Text("해제 대상");
								Select(Options_Buff, c.RemoveBuff, v => c.RemoveBuff = v);
							}
							if (IsRemoveByKey(c.Buff)) {
								Text("해제 대상");
								Select(Options_BuffAttr, c.RemoveAttr, v => c.RemoveAttr = v);
							}
							break;
						case Category.BuffName:
							c.Name = GUIX.TextField(Next(180f), c.Name);
							this.DropdownButton(
								Next(60f), "목록",
								() => BuffNames.Select(n => new Option(null, n)).ToArray(),
								o => c.Name = o.Text
							);
							break;
					}
					#endregion

					return y + LINE - area.yMin;
				}
				#endregion

				#region Dropdown
				private void DropdownButton(Rect rc, string text, Option[] options, Action<Option> onSelect)
					=> this.DropdownButton(rc, text, () => options, onSelect);
				private void DropdownButton(Rect rc, string text, Func<Option[]> options, Action<Option> onSelect) {
					var clicked = GUIX.Button(rc, "", GUIX.Colors.FrameBG, GUIX.Colors.FrameBGHover, GUIX.Colors.FrameBGActive);
					GUIX.Label(rc.Shrink(6, 0, 18, 0), text);
					GUIX.Label(rc.Shrink(rc.width - 16, 0, 0, 0), "▼", Color.gray, fontSize: 9);

					if (!clicked) return;

					GUIUtility.keyboardControl = 0;
					var pt = GUIUtility.GUIToScreenPoint(rc.position);
					var list = options();

					const float MAX_HEIGHT = 320f;
					var width = Mathf.Clamp(
						list.Length == 0 ? 0f : list.OrderByDescending(x => x.Text.Length).Take(8).Max(x => GUIX.Label(x.Text).x) + 48,
						Mathf.Max(rc.width, 140f), 420f
					);
					var height = Mathf.Min(MAX_HEIGHT, Mathf.Max(1, list.Length) * LINE + (HasSearch(list) ? LINE + GAP : 0f) + 4f);
					var popup = new Rect(pt.x, pt.y + rc.height, width, height);
					if (popup.yMax > Screen.height) // Not enough space to bottom
						popup.y = Mathf.Max(0f, pt.y - height);
					popup.x = Mathf.Clamp(popup.x, 0f, Mathf.Max(0f, Screen.width - width));

					this.dropdown = new Dropdown { rc = popup, options = list, onSelect = onSelect };
				}
				private static bool HasSearch(Option[] options) => options.Length > 15;

				private void DropdownContent(int id) {
					var d = this.dropdown;
					if (d == null) return;

					var e = Event.current;
					if (
						(e.type == EventType.MouseDown && !d.rc.Contains(e.mousePosition)) ||
						(e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
					) {
						this.dropdown = null;
						e.Use();
						return;
					}

					GUIX.DrawBorder(d.rc);
					GUIX.Fill(d.rc, Color_PopupBG);

					var rcList = d.rc.Shrink(2);
					var list = d.options;
					if (HasSearch(d.options)) {
						GUI.SetNextControlName("AdvSearch_Dropdown");
						d.search = GUIX.TextField(rcList.Height(LINE), d.search);
						if (d.search.Length == 0) {
							if (string.IsNullOrEmpty(Input.compositionString))
								GUIX.Label(rcList.Height(LINE).Shrink(6, 0), "검색...", Color.gray);
							if (GUI.GetNameOfFocusedControl() != "AdvSearch_Dropdown")
								GUI.FocusControl("AdvSearch_Dropdown");
						}
						else {
							list = list
								.Where(x => !x.IsHeader && x.Text.IndexOf(d.search, StringComparison.OrdinalIgnoreCase) >= 0)
								.ToArray();
						}
						rcList = rcList.Shrink(0, LINE + GAP, 0, 0);
					}

					var rcView = new Rect(0, 0, rcList.width - 16, Mathf.Max(rcList.height, list.Length * LINE));
					d.scroll.y = Mathf.Clamp(d.scroll.y, 0f, rcView.height - rcList.height);

					Option selected = null;
					d.scroll = GUIX.ScrollView(rcList, d.scroll, rcView, false, true, () => {
						var from = Mathf.Max(0, Mathf.FloorToInt(d.scroll.y / LINE));
						var to = Mathf.Min(list.Length, Mathf.CeilToInt((d.scroll.y + rcList.height) / LINE));
						for (var i = from; i < to; i++) {
							var o = list[i];
							var rcLine = new Rect(0, i * LINE, rcView.width, LINE);
							if (o.IsHeader) {
								GUIX.Heading(rcLine.Shrink(4, 0), o.Text, Color.gray);
								continue;
							}

							if (GUIX.Button(rcLine, "", GUIX.Colors.Empty, GUIX.Colors.FrameBGHover, GUIX.Colors.FrameBGActive))
								selected = o;
							GUIX.Label(rcLine.Shrink(12, 0, 0, 0), o.Text);
						}
					});

					if (selected != null) {
						this.dropdown = null;
						d.onSelect(selected);
					}
				}
				#endregion
			}
			#endregion
		}
	}
}
