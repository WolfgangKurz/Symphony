using Com.LuisPedroFonseca.ProCamera2D;

using GlobalDefines;

using HarmonyLib;

using LO_ClientNetwork;

using LOEventSystem;

using LOEventSystem.Msg;

using SLua;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading;

using UnityEngine;

namespace Symphony.Features {
	[Feature("SimpleUI")]
	internal class SimpleUI : MonoBehaviour {
		private static ulong SquadClear_LastUnsetPC = 0;

		private static ButtonChangeSupport Disassemble_Char_All_Buttons = null;
		private static ButtonChangeSupport Disassemble_Equip_All_Buttons = null;

		private static UIAtlas asset_masterAtlas = null;

		public static Table_MapStage LastBattleMap_Target { get; private set; }

		public void Start() {
			var harmony = new Harmony("Symphony.SimpleUI");

			#region Battle
			#region Last Battle Map & Last Offline Battle
			harmony.Patch(
				AccessTools.Method(typeof(Panel_GameModeMenu), "Start"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.LastBattleMap_Panel_GameModeMenu_Start))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_World), "Start"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.LastBattleMap_Panel_World_Start))
			);
			harmony.Patch(
				AccessTools.Method(typeof(SceneStageBattle), "Start"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Memorize_LastBattleMap))
			);
			harmony.Patch(
				AccessTools.PropertySetter(typeof(DataManager), nameof(DataManager.OfflineBattleInfo)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Memorize_LastOfflineBattle))
			);
			#endregion

			#region Bypass World Button while Offline Battle
			harmony.Patch(
				AccessTools.Method(typeof(Panel_GameModeMenu), nameof(Panel_GameModeMenu.OnBtnOfflineBattleCheck)),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.OfflineBattleBypass_Patch))
			);
			#endregion

			#region Map Enemy Preview
			harmony.Patch(
				AccessTools.Method(typeof(Panel_StageDetail), nameof(Panel_StageDetail.SetMapStage)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_MapEnemyPreview_SetMapStage))
			);
			#endregion
			#endregion

			#region ListItemDisplay + ListSearch
			#region Character Cost Display Defaultly Off on Character List
			harmony.Patch(
				AccessTools.Method(typeof(Panel_PcWarehouse), "Start"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_CharacterCostOff))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_AndroidInventory), "Start"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_CharacterCostOff))
			);
			#endregion

			#region Character List DoubleClick
			harmony.Patch(
				AccessTools.Method(typeof(Panel_PcWarehouse), nameof(Panel_PcWarehouse.ToogleChange)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_PCWarehouse_DoubleClick))
			);
			#endregion

			#region Smaller List Items + Enter To Search (in XXX_post)
			harmony.Patch(
				AccessTools.Method(typeof(Panel_PcWarehouse), "Start"),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_PCWarehouse_Start_pre)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_PCWarehouse_Start_post))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_AideInventory), "Start"),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_AideInventory_Start_pre)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_AideInventory_Start_post))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_AndroidInventory), "Start"),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_AndroidInventory_Start_pre)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_AndroidInventory_Start_post))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_CharacterBook), "Start"),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_CharacterBook_Start_pre)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_CharacterBook_Start_post))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_ItemInventory), "Start"),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_ItemInventory_Start_pre)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_ItemInventory_Start_post))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_ItemEquipInventory), "Start"),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_ItemEquipInventory_Start_pre)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_ItemEquipInventory_Start_post))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_ItemSelectInventory), "Start"),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_ItemSelectInventory_Start_pre)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_ItemSelectInventory_Start_post))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_TempInventory), "Start"),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_TempInventory_Start_pre)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_TempInventory_Start_post))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_MaterialWarehouse), "Start"),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_Consumable_Start_pre)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GridItemsPatch_Consumable_Start_post))
			);
			#endregion

			#region Extra Character Filter
			harmony.Patch(
				AccessTools.Method(typeof(Panel_BasePc), "Start"),
				postfix: new HarmonyMethod(typeof(CharacterFilter), nameof(CharacterFilter.Patch_BasePc_Start))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_BasePc), "IsFilterBodyType"),
				postfix: new HarmonyMethod(typeof(CharacterFilter), nameof(CharacterFilter.Patch_BasePc_IsFilterBodyType))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_BasePc), "InitPCFilter"),
				postfix: new HarmonyMethod(typeof(CharacterFilter), nameof(CharacterFilter.Patch_BasePc_InitPCFilter))
			);
			#endregion
			#endregion

			#region ListSorting
			#region Consumable List Sorting
			harmony.Patch(
				AccessTools.Method(typeof(DataManager), "GetItemConsumableEnchantCreate"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.DataSortPatch_DataManager_List))
			);
			harmony.Patch(
				AccessTools.Method(typeof(DataManager), "GetItemConsumableGift"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.DataSortPatch_DataManager_List))
			);
			harmony.Patch(
				AccessTools.Method(typeof(DataManager), "GetItemConsumableCollection"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.DataSortPatch_DataManager_List))
			);
			harmony.Patch(
				AccessTools.Method(typeof(DataManager), "GetItemConsumableSticker"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.DataSortPatch_DataManager_List))
			);
			#endregion

			#region Equipment List Sorting, Exclusive First
			harmony.Patch(
				AccessTools.Method(typeof(FilterItem), nameof(FilterItem.OnBtnSortRank)),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.EquipSort_Patch_Grade))
			);
			harmony.Patch(
				AccessTools.Method(typeof(FilterItem), nameof(FilterItem.OnBtnSortEnchantLevel)),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.EquipSort_Patch_EnchantLevel))
			);
			harmony.Patch(
				AccessTools.Method(typeof(FilterItem), nameof(FilterItem.OnBtnSortGetTime)),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.EquipSort_Patch_GetTime))
			);
			harmony.Patch(
				AccessTools.Method(typeof(FilterItem), nameof(FilterItem.OnBtnSortGetName)),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.EquipSort_Patch_Name))
			);
			harmony.Patch(
				AccessTools.Method(typeof(FilterItem), "FilterSetting"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.EquipSort_FilterSetting_post))
			);
			#endregion

			#region Sort by XXX
			harmony.Patch(
				AccessTools.Method(typeof(Panel_PcWarehouse), "Awake"),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Inject_SortByXXX_pre))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_AndroidInventory), "Awake"),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Inject_SortByXXX_pre))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_BasePc), "Start"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Inject_SortByXXX_post))
			);
			#endregion
			#endregion

			#region CharacterDetail
			#region NextPre
			harmony.Patch(
				AccessTools.Method(typeof(Panel_CharacterDetails), nameof(Panel_CharacterDetails.Start)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_CharacterDetail_NextPre))
			);
			#endregion

			#region Favorite
			harmony.Patch(
				AccessTools.Method(typeof(Panel_CharacterDetails), nameof(Panel_CharacterDetails.Start)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_CharacterDetail_Favorite))
			);

			harmony.Patch(
				AccessTools.Method(typeof(Panel_PcWarehouse), nameof(Panel_PcWarehouse.Start)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_BasePc_Favorite))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_AndroidInventory), nameof(Panel_AndroidInventory.Start)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_BasePc_Favorite))
			);

			harmony.Patch(
				AccessTools.Method(typeof(Panel_PcWarehouse), nameof(Panel_PcWarehouse.ToogleChange)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_BasePc_ToggleChange))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_PcWarehouse), "SetDisassemble"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_PcWarehouse_SetDisassemble_Favorite))
			);
			#endregion

			#region Better Stat Enchant
			harmony.Patch(
				AccessTools.Method(typeof(Panel_Workbench), nameof(Panel_Workbench.OnRefreshPCEnchant)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_PCStatEnchant_Update))
			);

			harmony.Patch(
				AccessTools.Method(typeof(Panel_Workbench), nameof(Panel_Workbench.OnBtnStatMinus)),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_PCStatEnchant_Minus))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_Workbench), nameof(Panel_Workbench.OnBtnStatPlus)),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_PCStatEnchant_Plus))
			);

			harmony.Patch(
				AccessTools.Method(typeof(Panel_Workbench), nameof(Panel_Workbench.OnBtnPCEnchantOk)),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_PCStatEnchant_OK))
			);

			harmony.Patch(
				AccessTools.Method(typeof(Panel_Workbench), "HandlePakcetPCEnchantReset"),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_Workbench_HandlePacketPCEnchantReset))
			);
			#endregion
			#endregion

			#region Workbench
			#region Preview Making
			harmony.Patch(
				AccessTools.Method(typeof(UIUnitMake), "SetMaking"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_Preview_UnitMaking_Display))
			);
			harmony.Patch(
				AccessTools.Method(typeof(UIUnitMake), "SetComplate"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_Preview_UnitMaking_Display))
			);
			harmony.Patch(
				AccessTools.Method(typeof(UIUnitMake), "SetReady"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_Preview_UnitMaking_Display_Clear))
			);

			harmony.Patch(
				AccessTools.Method(typeof(UIEquipMake), "SetMaking"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_Preview_EquipMaking_Display))
			);
			harmony.Patch(
				AccessTools.Method(typeof(UIEquipMake), "SetComplate"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_Preview_EquipMaking_Display))
			);
			harmony.Patch(
				AccessTools.Method(typeof(UIEquipMake), "SetReady"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_Preview_EquipMaking_Display_Clear))
			);
			#endregion

			#region Disassemble Select All Characters & Equips
			harmony.Patch(
				AccessTools.Method(typeof(Panel_PcWarehouse), "Start"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_Disassemble_AllSelect_Char))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_ItemSelectInventory), "Start"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_Disassemble_AllSelect_Equip))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_PcWarehouse), "RefreshTotalSelectBtn"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_Disassemble_Char_RefreshTotalSelectBtn))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_ItemSelectInventory), "RefreshTotalSelectBtn"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_Disassemble_Equip_RefreshTotalSelectBtn))
			);
			#endregion
			#endregion

			#region Composite
			#region Scrapbook Must Be Fancy
			harmony.Patch(
				AccessTools.Method(typeof(Panel_CharacterBookDetail), nameof(Panel_CharacterBookDetail.OnBtnView)),
				transpiler: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_ScrapbookMBF_NoRotate))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_CharacterBookDetail), "change"),
				transpiler: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_ScrapbookMBF_NoRotate_final))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_CharacterBookDetail), "OnBtnView"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.ScrapbookMBF_ChangeButton))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_CharacterBookDetail), "coModeLoad"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.ScrapbookMBF_Model_BGOnLoad))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_CharacterBookDetail), "RefreshSkinAndWound"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.ScrapbookMBF_Skin_BGOnLoad))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_CharacterBookDetail), "Start"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.ScrapbookMBF_Start))
			);
			#endregion

			#region Exchange: No messy hand
			harmony.Patch(
				AccessTools.Method(typeof(Panel_ExShop), nameof(Panel_ExShop.Start)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_Exchange_HideSoldOut))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_ExShop), "RefreshConsumableView"),
				transpiler: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_Exchange_ConsumableList))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_ExShopBuyMsg), nameof(Panel_ExShopBuyMsg.SetExShopData), [typeof(Table_ExShop), typeof(Panel_ExShop)]),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_Exchange_ShopPopup))
			);

			harmony.Patch(
				AccessTools.Method(typeof(Panel_ExShopBuyMsg), "GetMaxCount"),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_Exchange_ShopPopup_GetMaxCount))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_ExShopBuyMsg), nameof(Panel_ExShopBuyMsg.OnBtnBuy)),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_Exchange_ShopPopup_OnBtnBuy))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_ExShop), "HandlePakcetExShopBuy"),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_HandlePacketExShopBuy))
			);
			#endregion

			#region Better Facility Inventory
			harmony.Patch(
				AccessTools.Method(typeof(Scene_LivingStation), "GetFacilityNewMenuList"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.BetterFacilityInventory_FacilityInstallation_NewMenuList))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Scene_LivingStation), "GetFacilityStorageMenuList"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.BetterFacilityInventory_FacilityInstallation_StorageMenuList))
			);
			harmony.Patch(
				AccessTools.Method(typeof(UIFacilityInstallCell), "UpdateData"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.BetterFacilityInventory_FacilityInstallCell_UpdateData))
			);
			#endregion

			#region Give me back LivingStation navigation
			harmony.Patch(
				AccessTools.Method(typeof(Panel_LivingStation), "Start"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GiveMeBackLivingStationNavigation_Start))
			);

			harmony.Patch(
				AccessTools.Method(typeof(Panel_LivingStation), "ShowBackMenu"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.GiveMeBackLivingStationNavigation_ShowBackMenu))
			);
			#endregion
			#endregion

			#region Benefit
			harmony.Patch(
				AccessTools.PropertyGetter(typeof(DataManager), nameof(DataManager.NormalVoteBenefitList)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.BenefitDisplay_Normal))
			);
			harmony.Patch(
				AccessTools.PropertyGetter(typeof(DataManager), nameof(DataManager.FinalVoteBenefitList)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.BenefitDisplay_Final))
			);
			#endregion

			////////////////////////////////////////////////////////////

			#region Squad Clear Button
			harmony.Patch(
				AccessTools.Method(typeof(Panel_SquadInfo), "Start"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_Squad_Clear))
			);
			EventManager.StartListening(this, 12U, new Action<WebResponseState>(this.HandlePacketUnsetPcToSquad));
			EventManager.StartListening(this, 197U, new Action<WebResponseState>(this.HandlePacketInfiniteWarUnsetPcToSquad));
			#endregion

			#region Scroll Acceleration
			harmony.Patch(
				AccessTools.Method(typeof(UIReuseScrollView), nameof(UIReuseScrollView.Scroll)),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Accelerate_ScrollDelta))
			);
			harmony.Patch(
				AccessTools.Method(typeof(UIScrollView), nameof(UIScrollView.Scroll)),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Accelerate_ScrollDelta))
			);
			harmony.Patch(
				AccessTools.Method(typeof(UIScrollView2), nameof(UIScrollView2.Scroll)),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Accelerate_ScrollDelta))
			);

			harmony.Patch(
				AccessTools.Method(typeof(ProCamera2DPanAndZoom), "Pan"),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Accelerate_CameraPanDelta))
			);
			harmony.Patch(
				AccessTools.Method(typeof(ProCamera2DPanAndZoom), "Zoom"),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Accelerate_CameraZoomDelta))
			);
			#endregion

			#region Invalidate UILabel after back from hiding Dialog Novel
			harmony.Patch(
				AccessTools.Method(typeof(Panel_DialogNovel), "UIHideCheck"),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_UILabel_for_DialogNovel))
			);
			#endregion

			#region Scrollable Consumable Description
			harmony.Patch(
				AccessTools.Method(typeof(Panel_MaterialWarehouse), nameof(Panel_MaterialWarehouse.Start)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Consumable_Description_Patch))
			);
			harmony.Patch(
				AccessTools.Method(typeof(Panel_MaterialWarehouse), nameof(Panel_MaterialWarehouse.RefreshData)),
				postfix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Consumable_Description_Patch_RefreshData))
			);
			#endregion

			#region ---- Invalidate UILabel after screen size changed
			harmony.Patch(
				AccessTools.Method(typeof(WindowsGameManager), "CustomWndProc"),
				prefix: new HarmonyMethod(typeof(SimpleUI), nameof(SimpleUI.Patch_UILabel_Resolution_After_Screen_Resize))
			);
			#endregion
		}

		private static void LazyInit() {
			if (asset_masterAtlas == null) {
				asset_masterAtlas = SingleTon<ResourceManager>.Instance.LoadAtlas("masterAtlas");
			}
		}

		#region Battle
		#region Last Battle Map & Last Offline Battle
		private const float GameModeMenu_ColLeft = 460.8f;
		private const float GameModeMenu_ColRight = 769.4f;
		private const float GameModeMenu_RowTop = 348.3f;
		private const float GameModeMenu_RowBottom = 105.7f;
		private const int GameModeMenu_BtnWidth = 318;
		private const int GameModeMenu_BtnHeight = 252;
		private const float GameModeMenu_ContentLeft = -124f;
		private const string GameModeMenu_BtnSprite = "UI_SelectWorldBtn_MainStory_Quarter";

		private static void LastBattleMap_Panel_GameModeMenu_Start(Panel_GameModeMenu __instance) {
			var use_lastBattle = Conf.SimpleUI.Use_LastBattleMap.Value;
			var use_lastOffline = Conf.SimpleUI.Use_LastOfflineBattle.Value;
			if (!use_lastBattle && !use_lastOffline) return;

			var goMain = __instance.XGetFieldValue<GameObject>("_goMain"); // REBOOT
			var goOldMain = __instance.XGetFieldValue<GameObject>("_goOldMain"); // CLASSIC
			if (goMain == null || goOldMain == null
				|| goMain.transform.parent != goOldMain.transform.parent
				|| goMain.transform.Find("DefaultBtnNewMain") == null
			) {
				Plugin.Logger.LogWarning("[Symphony::SimpleUI] Unexpected GameModeMenu structure, skip LastBattleMap buttons");
				return;
			}

			// CLASSIC -> top-right
			GameModeMenu_SetupQuarterButton(goOldMain, GameModeMenu_ColRight, GameModeMenu_RowTop);

			// REBOOT -> top-left
			GameModeMenu_ReshapeRebootButton(goMain);

			// LAST -> bottom-left, OFFLINE -> bottom-right
			if (use_lastBattle)
				GameModeMenu_CreateLastMapButton(
					__instance, goMain, goOldMain,
					"LastBattle", "LAST", Conf.SimpleUI.LastBattleMapKey,
					GameModeMenu_ColLeft, GameModeMenu_RowBottom
				);
			if (use_lastOffline)
				GameModeMenu_CreateLastMapButton(
					__instance, goMain, goOldMain,
					"LastOfflineBattle", "OFFLINE", Conf.SimpleUI.LastOfflineBattleKey,
					GameModeMenu_ColRight, GameModeMenu_RowBottom
				);
		}

		private static void GameModeMenu_SetupQuarterButton(GameObject btn, float x, float y) {
			const int W = GameModeMenu_BtnWidth;
			const int H = GameModeMenu_BtnHeight;

			var tr = btn.transform;
			tr.localPosition = new Vector3(x, y, tr.localPosition.z);

			var bgsp = tr.Find("BgSp")?.GetComponent<UISprite>();
			if (bgsp != null) {
				bgsp.atlas = Atlas.atlas;
				bgsp.spriteName = GameModeMenu_BtnSprite;
				bgsp.type = UIBasicSprite.Type.Simple;
				bgsp.pivot = UIWidget.Pivot.Center; // moves transform, position reset below
				bgsp.width = W;
				bgsp.height = H;
				bgsp.transform.localPosition = Vector3.zero;
			}

			var box = btn.GetComponent<BoxCollider>();
			if (box != null) {
				box.center = new Vector3(-3.82f, 0f, 0f);
				box.size = new Vector3(W - 3.64f, H - 4.77f, 0f);
			}

			var lb = tr.Find("Lb");
			if (lb != null)
				lb.localPosition = new Vector3(GameModeMenu_ContentLeft, H / 2f - 56f, lb.localPosition.z);
		}

		private static void GameModeMenu_ReshapeRebootButton(GameObject goMain) {
			const int W = GameModeMenu_BtnWidth;
			const int H = GameModeMenu_BtnHeight;
			const float L = GameModeMenu_ContentLeft;

			GameModeMenu_SetupQuarterButton(goMain, GameModeMenu_ColLeft, GameModeMenu_RowTop);

			var tr = goMain.transform;

			var leftDay = tr.Find("LeftDayLb");
			if (leftDay != null)
				leftDay.localPosition = new Vector3(L, H / 2f - 96f, leftDay.localPosition.z);

			var def = tr.Find("DefaultBtnNewMain");
			if (def != null) {
				def.localPosition = Vector3.zero;

				var tsp = def.Find("TextSetPositionUiSprite");
				if (tsp != null) {
					// Stop repositioning red dot
					var posComp = tsp.GetComponent<UI_MyTextRightSetPositionUiSprite>();
					if (posComp != null) {
						posComp.StopAllCoroutines();
						posComp.enabled = false;
						DestroyImmediate(posComp);
					}

					// Hide "전투 지도" text
					tsp.Find("TitleLb")?.gameObject.SetActive(false);

					// Red dot -> top-right of REBOOT
					var dot = tsp.Find("!");
					if (dot != null) {
						dot.SetParent(tr, false);
						dot.localPosition = new Vector3(W / 2f - 28f, H / 2f - 28f, 0f);
						dot.GetComponent<UIWidget>()?.ParentHasChanged();
					}
				}

				var title = def.Find("ChapterTitleLb")?.GetComponent<UILabel>();
				if (title != null) {
					title.overflowMethod = UILabel.Overflow.ShrinkContent;
					title.fontSize = 40;
					title.width = 270;
					title.height = 44;
					title.transform.localPosition = new Vector3(L, -30f, title.transform.localPosition.z);
				}

				var num = def.Find("ChapterNumLb")?.GetComponent<UILabel>();
				if (num != null) {
					num.fontSize = 28;
					num.transform.localPosition = new Vector3(L, -70f, num.transform.localPosition.z);
				}
			}

			// Offline battle overlay (shown instead of DefaultBtnNewMain while offline battle running)
			var ob = tr.Find("OfflineBattle");
			if (ob != null) {
				ob.localPosition = Vector3.zero;

				var obWidget = ob.GetComponent<UIWidget>();
				if (obWidget != null) {
					obWidget.width = W;
					obWidget.height = H;
				}
				var obBox = ob.GetComponent<BoxCollider>();
				if (obBox != null) {
					obBox.center = new Vector3(-3.82f, 0f, 0f);
					obBox.size = new Vector3(W - 3.64f, H - 4.77f, 0f);
				}

				// Converts quarter-center coords to TopLeft pivot coords
				Vector3 TL(float x, float y) => new(x + W / 2f, y - H / 2f, 0f);

				var inProgress = ob.Find("InProgress");
				if (inProgress != null) {
					inProgress.localPosition = new Vector3(-W / 2f, H / 2f, 0f);
					var w = inProgress.GetComponent<UIWidget>();
					if (w != null) {
						w.width = W;
						w.height = H;
					}

					var ipTitle = inProgress.Find("TitleLb")?.GetComponent<UILabel>();
					if (ipTitle != null) {
						ipTitle.pivot = UIWidget.Pivot.Left;
						ipTitle.fontSize = 32;
						ipTitle.transform.localPosition = TL(L, 20f);
					}

					var ipIcon = inProgress.Find("LodingIcon");
					if (ipIcon != null) ipIcon.localPosition = TL(125f, 20f);

					var ipTime = inProgress.Find("RemainTimeLb")?.GetComponent<UILabel>();
					if (ipTime != null) {
						ipTime.fontSize = 40;
						ipTime.transform.localPosition = TL(L, -25f);
					}

					var ipStage = inProgress.Find("StageLb")?.GetComponent<UILabel>();
					if (ipStage != null) {
						ipStage.fontSize = 28;
						ipStage.transform.localPosition = TL(L, -55f);
					}
				}

				var complete = ob.Find("Complete");
				if (complete != null) {
					complete.localPosition = Vector3.zero;
					var w = complete.GetComponent<UIWidget>();
					if (w != null) {
						w.width = W;
						w.height = H;
					}

					var cTsp = complete.Find("TextSetPositionUiSprite");
					if (cTsp != null) {
						cTsp.localPosition = new Vector3(L + 1f, 20f, 0f); // Label is at (-125, 0)
						var cLabel = cTsp.Find("Label")?.GetComponent<UILabel>();
						if (cLabel != null) cLabel.fontSize = 32;
					}

					var cStage = complete.Find("StageLb")?.GetComponent<UILabel>();
					if (cStage != null) {
						cStage.fontSize = 28;
						cStage.transform.localPosition = new Vector3(L, -15f, 0f); // TopLeft pivot
					}
				}
			}
		}

		private static void GameModeMenu_CreateLastMapButton(
			Panel_GameModeMenu instance,
			GameObject goMain,
			GameObject goOldMain,
			string name,
			string label,
			BepInEx.Configuration.ConfigEntry<string> keyConf,
			float x,
			float y
		) {
			var map = SingleTon<DataManager>.Instance.GetTableChapterStage(keyConf.Value);
			var chapter = map != null
				? SingleTon<DataManager>.Instance.GetTableMapChapter(map.ChapterIndex)
				: null;

			if (!string.IsNullOrEmpty(chapter?.Event_Category)) {
				var evChapter = SingleTon<DataManager>.Instance.GetTableEventChapter(chapter.Key);
				if (evChapter == null || evChapter.Event_OpenType == 0) { // Closed event
					Plugin.Logger.LogWarning($"[Symphony::SimpleUI] {name} map was event and closed, reset to none");

					keyConf.Value = "";
					map = null;
					chapter = null;
				}
			}

			var btn = GameObject.Instantiate(goOldMain, goOldMain.transform.parent, false);
			btn.name = name;
			btn.transform.localScale = Vector3.one;
			GameModeMenu_SetupQuarterButton(btn, x, y);

			{ // Button label
				var lb = btn.transform.Find("Lb");
				if (lb != null) {
					var loc = lb.GetComponent<UILocalize>();
					if (loc != null) DestroyImmediate(loc);
					lb.GetComponent<UILabel>().text = label;
				}
			}

			var chapterName = !string.IsNullOrEmpty(chapter?.Event_Category)
				? SingleTon<DataManager>.Instance.GetTableEventChapterByCategory()
					.Find(x => x.Event_Category == chapter.Event_Category)
					?.Event_CategoryName?.Localize() ?? ""
				: chapter?.ChapterString ?? "";

			{ // Stage labels, copied from REBOOT
				var def = goMain.transform.Find("DefaultBtnNewMain");

				var srcTitle = def?.Find("ChapterTitleLb");
				if (srcTitle != null) {
					var title = GameObject.Instantiate(srcTitle.gameObject, btn.transform, false);
					title.name = "StageTitleLb";
					title.transform.localPosition = srcTitle.localPosition;
					title.GetComponent<UILabel>().text = map?.StageName?.Localize() ?? "";
				}

				var srcNum = def?.Find("ChapterNumLb");
				if (srcNum != null) {
					var num = GameObject.Instantiate(srcNum.gameObject, btn.transform, false);
					num.name = "StageNumLb";
					num.transform.localPosition = srcNum.localPosition;
					num.GetComponent<UILabel>().text = map != null
						? $"{chapterName}. {map.StageIdxString}"
						: "";
				}
			}

			var uiBtn = btn.GetComponent<UIButton>();
			uiBtn.onClick.Clear();
			uiBtn.onClick.Add(new(() => {
				if (map == null) return;
				GameModeMenu_GoToMap(map, chapter);
			}));

			// Same press tween as REBOOT/CLASSIC
			try {
				instance.XGetMethodVoid<GameObject>("RegisterMainButtonPressTween").Invoke(btn);
			} catch (Exception e) {
				Plugin.Logger.LogWarning($"[Symphony::SimpleUI] Failed to register press tween for {name}: {e.Message}");
			}
		}

		private static void GameModeMenu_GoToMap(Table_MapStage map, Table_MapChapter chapter) {
			SimpleUI.LastBattleMap_Target = SingleTon<GameManager>.Instance.IsPlayingOfflineBattle ? null : map;

			SingleTon<GameManager>.Instance.MapInit();
			SingleTon<GameManager>.Instance.MapChapter = chapter;
			SingleTon<GameManager>.Instance.MapStage = map;
			SingleTon<GameManager>.Instance.PlayMapStage = map;

			if (string.IsNullOrEmpty(chapter?.Event_Category)) {
				SingleTon<GameManager>.Instance.GameMode = GAME_MODE.STORY;
			}
			else {
				SingleTon<GameManager>.Instance.MapEventChapter = SingleTon<DataManager>.Instance.GetTableEventChapter(chapter.Key);
				SingleTon<GameManager>.Instance.GameMode = GAME_MODE.EVENT;
			}

			Handler.Broadcast(new SceneChange(Const.Scene_World)); // __instance.ShowScene(Const.Scene_World);
		}
		private static void LastBattleMap_Panel_World_Start(Panel_World __instance) {
			__instance.XGetMethodVoid<Table_MapChapter>("SetPanelChapter")
				.Invoke(SingleTon<GameManager>.Instance.MapChapter);

			if (SimpleUI.LastBattleMap_Target != null) {
				var uiStage = __instance.GetComponentsInChildren<UIStage>()
					.FirstOrDefault(x => x.tMapStage == SimpleUI.LastBattleMap_Target);

				if (uiStage != null) uiStage.OnBtnStage();

				SimpleUI.LastBattleMap_Target = null;
			}
		}

		private static void Memorize_LastBattleMap() {
			var map = SingleTon<GameManager>.Instance.MapStage;
			if (map == null) return;

			if (map.GameModeType == (int)GAME_MODE.STORY || map.GameModeType == (int)GAME_MODE.EVENT) {
				if (Conf.SimpleUI.Use_LastBattleMap.Value)
					Plugin.Logger.LogInfo("[Symphony::SimpleUI] Last battle stage is " + map.Key);

				// Last visited battle map always be logged
				Conf.SimpleUI.LastBattleMapKey.Value = map.Key;
			}
		}
		private static void Memorize_LastOfflineBattle(AutoRepeatInfo value) {
			if (Conf.SimpleUI.Use_LastOfflineBattle.Value)
				Plugin.Logger.LogInfo("[Symphony::SimpleUI] Last offline battle stage is " + value.StageKey);

			if (value != null && !string.IsNullOrEmpty(value.StageKey))
				Conf.SimpleUI.LastOfflineBattleKey.Value = value.StageKey;
		}
		#endregion

		#region Bypass World Button while Offline Battle
		private static bool OfflineBattleBypass_Patch(Panel_GameModeMenu __instance) {
			if (!Conf.SimpleUI.Use_OfflineBattle_Bypass.Value) return true;

			__instance.OnBtnMainStroyMode(); // OnBtnOfflineBattleCheck
			return false;
		}
		#endregion

		#region Map Enemy Preview
		private static void Patch_MapEnemyPreview_SetMapStage(Panel_StageDetail __instance, Table_MapStage mapStage) {
			if (!Conf.SimpleUI.Use_MapEnemyPreview.Value) return;

			var goCommon = __instance.XGetFieldValue<GameObject>("_goCommonStage");
			if (goCommon == null) return;

			try {
				var SquadSelectEW = SingleTon<ResourceManager>.Instance.LoadUIPrefab("Panel_SquadSelectEW");
				var RightMenuParent = GameObject.Instantiate(
					SquadSelectEW.transform.Find("rightmenu").gameObject,
					goCommon.transform
				);

				Destroy(RightMenuParent.transform.Find("Battle_Title").gameObject);
				Destroy(RightMenuParent.transform.Find("Battle_Option").gameObject);

				var goTabs = RightMenuParent.transform.Find("Tabs").gameObject;
				var goTabInfos = RightMenuParent.transform.Find("TabInfos").gameObject;

				var TabInfos = new GameObject[] {
					goTabInfos.transform.GetChild(0).gameObject,
					goTabInfos.transform.GetChild(1).gameObject,
				};
				TabInfos[1].transform.DestroyChildren();
				Destroy(goTabInfos.transform.GetChild(2).gameObject);

				var toggles = new UIToggle[] {
					goTabs.transform.GetChild(0).GetComponent<UIToggle>(),
					goTabs.transform.GetChild(1).GetComponent<UIToggle>(),
				};
				Destroy(goTabs.transform.GetChild(2).gameObject);

				RightMenuParent.transform.localPosition = new Vector3(-540f, 420f, 0f);
				TabInfos[0].transform.localPosition += new Vector3(120f, -50f, 0f);
				TabInfos[1].transform.localPosition = new Vector3(660f, 180f, 0f);

				for (var btnIdx = 0; btnIdx < toggles.Length; btnIdx++) {
					var _btnIdx = btnIdx;
					var go_TabButton = toggles[btnIdx].gameObject;
					var btn = go_TabButton.GetComponent<UIButton>();
					btn.onClick.Clear();
					btn.onClick.Add(new(() => {
						for (var i = 0; i < TabInfos.Length; i++)
							TabInfos[i].SetActive(i == _btnIdx);
					}));
				}

				goCommon.transform.Find("DecoSp (1)").gameObject.SetActive(false);

				var pcList = goCommon.transform.Find("MissingPCList");
				pcList.SetParent(TabInfos[1].transform);
				pcList.localPosition = Vector3.zero;

				var itemList = goCommon.transform.Find("ItemList");
				itemList.SetParent(TabInfos[1].transform);
				itemList.localPosition = Vector3.zero;

				var clearLb = goCommon.transform.Find("ClearLb");
				clearLb.SetParent(TabInfos[1].transform);
				clearLb.localPosition = new Vector3(-850f, -345f, 0f);

				var clearCondition = goCommon.transform.Find("ClearCondition");
				clearCondition.SetParent(TabInfos[1].transform);
				clearCondition.localPosition = new Vector3(-120f, -595f, 0f);

				// Make grid
				var _gridMonsterInfo = TabInfos[0].GetComponentInChildren<UIGrid>(true);
				var _uiCenterOnMonster = TabInfos[0].GetComponentInChildren<UICenterOnChild>(true);

				{
					var btnLeft = TabInfos[0].transform.Find("LeftArrow").GetComponent<UIButton>();
					btnLeft.onClick.Clear();
					btnLeft.onClick.Add(new(() => _uiCenterOnMonster.Previous(false)));
					btnLeft.GetComponent<UISprite>().depth = 3;

					var btnRight = TabInfos[0].transform.Find("RightArrow").GetComponent<UIButton>();
					btnRight.onClick.Clear();
					btnRight.onClick.Add(new(() => _uiCenterOnMonster.Next(false)));
					btnRight.GetComponent<UISprite>().depth = 3;
				}

				_gridMonsterInfo.transform.DestroyChildren();

				void GridFn(List<string> grp, int id) {
					if (grp != null && grp.Count > 0) {
						var tmg = SingleTon<DataManager>.Instance.GetTableMobGroup(grp[0]);
						if (tmg != null)
							_gridMonsterInfo.gameObject.AddChild(SingleTon<ResourceManager>.Instance.LoadUIPrefab("UIStageMonsterInfo"))
								.GetComponent<UIStageMonsterInfo>()
								.SetData(tmg, id);
					}
				}
				GridFn(mapStage.WaveMobGroup1, 1);
				GridFn(mapStage.WaveMobGroup2, 2);
				GridFn(mapStage.WaveMobGroup3, 3);
				GridFn(mapStage.WaveMobGroup4, 4);
				GridFn(mapStage.WaveMobGroup5, 5);

				_gridMonsterInfo.repositionNow = true;

				toggles[0].GetComponent<UIWidget>().depth = 2;
				toggles[1].GetComponent<UIWidget>().depth = 2;

				foreach (var lbl in toggles[1].GetComponentsInChildren<UILabel>(true)) {
					var loc = lbl.GetComponent<UILocalize>();
					if (loc != null) Destroy(loc);
					lbl.text = "스테이지 정보";
				}

				IEnumerator LazyStart() {
					yield return null;
					EventDelegate.Execute(toggles[1].GetComponent<UIButton>().onClick);
					toggles[1].XGetMethodVoid("OnClick").Invoke();
				}
				__instance.StartCoroutine(LazyStart());
			} catch (Exception e) {
				Plugin.Logger.LogError(e);
			}
		}
		#endregion
		#endregion

		#region ListItemDisplay + ListSearch
		#region Character Cost Display Defaultly Off on Character List
		private static void Patch_CharacterCostOff(Panel_Base __instance) {
			if (!Conf.SimpleUI.Default_CharacterCost_Off.Value) return;

			var OnBtnCost = __instance.GetType()
				.GetMethod("OnBtnCost", BindingFlags.Instance | BindingFlags.Public);
			if (OnBtnCost == null) return;

			var _costToggle = (UIToggle)__instance.GetType()
				.GetField("_costToggle", BindingFlags.Instance | BindingFlags.NonPublic)
				.GetValue(__instance);
			_costToggle.value = false;
			OnBtnCost.Invoke(__instance, []);
		}
		#endregion

		#region Character List DoubleClick
		private static void Patch_PCWarehouse_DoubleClick(Panel_PcWarehouse __instance) {
			// Transpiling make broken IL codes
			if (!Conf.SimpleUI.DblClick_CharWarehouse.Value) return;

			// 2 = Panel_PcWarehouse.WAREHOUSETYPE.INVENTYPE_WAREHOUSE
			if (__instance.XGetFieldValue<byte>("_invenType") == 2) {
				var _grid = __instance.XGetFieldValue<UIReuseGrid>("_reUseGrid");
				var m_listData = _grid.XGetFieldValue<List<IReuseCellData>>("m_listData");
				foreach (var _cell in m_listData) {
					var cell = _cell as ItemCellInvenCharacter;
					cell.callbackDoubleClick = () => {
						var _selected = __instance.XGetFieldValue<ClientPcInfo>("_SelectPCInfo");
						if (!_selected.IsModulePc()) __instance.OnBtnDetailGo();
					};
				}
			}
		}
		#endregion

		#region Smaller List Items
		private const float SMALL_ORIGINAL6_RATIO = (1f / 8f * 6f); // 6 -> 8
		private const float SMALL_ORIGINAL5_RATIO = (1f / 7f * 5f); // 5 -> 7
		private const float SMALL_CONSUMABLE_RATIO = (1f / 7f * 6f); // 6 -> 7
		private static void GridItemsPatch_PCWarehouse_Start_pre(Panel_PcWarehouse __instance) {
			if (!Conf.SimpleUI.Small_CharWarehouse.Value) return;

			var _reUseGrid = __instance.XGetFieldValue<UIReuseGrid>("_reUseGrid");

			_reUseGrid.m_Column = 8;
			_reUseGrid.m_cellWidth = (int)(_reUseGrid.m_cellWidth * SMALL_ORIGINAL6_RATIO);
			_reUseGrid.m_cellHeight = (int)(_reUseGrid.m_cellHeight * SMALL_ORIGINAL6_RATIO);

			__instance.HeightInvenSquad = (int)(__instance.HeightInvenSquad * SMALL_ORIGINAL6_RATIO);
		}
		private static void GridItemsPatch_PCWarehouse_Start_post(Panel_PcWarehouse __instance) {
			if (Conf.SimpleUI.Small_CharWarehouse.Value) {
				var _reUseGrid = __instance.XGetFieldValue<UIReuseGrid>("_reUseGrid");
				var m_cellList = _reUseGrid.XGetFieldValue<UIReuseScrollViewCell[]>("m_cellList");

				foreach (var cell in m_cellList) {
					cell.transform.localScale = new Vector3(SMALL_ORIGINAL6_RATIO, SMALL_ORIGINAL6_RATIO, SMALL_ORIGINAL6_RATIO);
				}
			}

			if (Conf.SimpleUI.EnterToSearch_CharWarehouse.Value) {
				var _inputSearch = __instance.XGetFieldValue<UIInput>("_inputSearch");
				_inputSearch.onReturnKey = UIInput.OnReturnKey.Submit;
				_inputSearch.onSubmit.Add(new(() => {
					if (string.IsNullOrEmpty(_inputSearch.value)) {
						var ev = _inputSearch.transform.Find("BtnReset")?.gameObject.GetComponent<UIButton>()?.onClick;
						if (ev != null) EventDelegate.Execute(ev);
					}
					else {
						var ev = _inputSearch.transform.Find("BtnSearch")?.gameObject.GetComponent<UIButton>()?.onClick;
						if (ev != null) EventDelegate.Execute(ev);
					}
				}));
			}
		}
		private static void GridItemsPatch_AideInventory_Start_pre(Panel_AideInventory __instance) {
			if (!Conf.SimpleUI.Small_CharSelection.Value) return;

			var _reUseGrid = __instance.XGetFieldValue<UIReuseGrid>("_reUseGrid");

			_reUseGrid.m_Column = 8;
			_reUseGrid.m_cellWidth = (int)(_reUseGrid.m_cellWidth * SMALL_ORIGINAL6_RATIO);
			_reUseGrid.m_cellHeight = (int)(_reUseGrid.m_cellHeight * SMALL_ORIGINAL6_RATIO);
		}
		private static void GridItemsPatch_AideInventory_Start_post(Panel_AideInventory __instance) {
			if (Conf.SimpleUI.Small_CharSelection.Value) {
				var _reUseGrid = __instance.XGetFieldValue<UIReuseGrid>("_reUseGrid");
				var m_cellList = _reUseGrid.XGetFieldValue<UIReuseScrollViewCell[]>("m_cellList");

				foreach (var cell in m_cellList) {
					cell.transform.localScale = new Vector3(SMALL_ORIGINAL6_RATIO, SMALL_ORIGINAL6_RATIO, SMALL_ORIGINAL6_RATIO);
				}
			}

			if (Conf.SimpleUI.EnterToSearch_CharSelection.Value) {
				var _inputSearch = __instance.XGetFieldValue<UIInput>("_inputSearch");
				_inputSearch.onReturnKey = UIInput.OnReturnKey.Submit;
				_inputSearch.onSubmit.Add(new(() => {
					if (string.IsNullOrEmpty(_inputSearch.value)) {
						var ev = _inputSearch.transform.Find("BtnReset")?.gameObject.GetComponent<UIButton>()?.onClick;
						if (ev != null) EventDelegate.Execute(ev);
					}
					else {
						var ev = _inputSearch.transform.Find("BtnSearch")?.gameObject.GetComponent<UIButton>()?.onClick;
						if (ev != null) EventDelegate.Execute(ev);
					}
				}));
			}
		}
		private static void GridItemsPatch_AndroidInventory_Start_pre(Panel_AndroidInventory __instance) {
			if (!Conf.SimpleUI.Small_CharSelection.Value) return;

			var _reUseGrid = __instance.XGetFieldValue<UIReuseGrid[]>("_reUseGrid");
			foreach (var grid in _reUseGrid) {
				grid.m_Column = 8;
				grid.m_cellWidth = (int)(grid.m_cellWidth * SMALL_ORIGINAL6_RATIO);
				grid.m_cellHeight = (int)(grid.m_cellHeight * SMALL_ORIGINAL6_RATIO);
			}
		}
		private static void GridItemsPatch_AndroidInventory_Start_post(Panel_AndroidInventory __instance) {
			if (Conf.SimpleUI.Small_CharSelection.Value) {
				var _reUseGrid = __instance.XGetFieldValue<UIReuseGrid[]>("_reUseGrid");
				foreach (var grid in _reUseGrid) {
					var m_cellList = grid.XGetFieldValue<UIReuseScrollViewCell[]>("m_cellList");
					foreach (var cell in m_cellList) {
						cell.transform.localScale = new Vector3(SMALL_ORIGINAL6_RATIO, SMALL_ORIGINAL6_RATIO, SMALL_ORIGINAL6_RATIO);
					}
				}
			}

			if (Conf.SimpleUI.EnterToSearch_CharSelection.Value) {
				var _inputSearch = __instance.XGetFieldValue<UIInput>("_inputSearch");
				_inputSearch.onReturnKey = UIInput.OnReturnKey.Submit;
				_inputSearch.onSubmit.Add(new(() => {
					if (string.IsNullOrEmpty(_inputSearch.value)) {
						var ev = _inputSearch.transform.Find("BtnReset")?.gameObject.GetComponent<UIButton>()?.onClick;
						if (ev != null) EventDelegate.Execute(ev);
					}
					else {
						var ev = _inputSearch.transform.Find("BtnSearch")?.gameObject.GetComponent<UIButton>()?.onClick;
						if (ev != null) EventDelegate.Execute(ev);
					}
				}));
			}
		}
		private static void GridItemsPatch_CharacterBook_Start_pre(Panel_CharacterBook __instance) {
			if (!Conf.SimpleUI.Small_ItemWarehouse.Value) return;

			var _grid = __instance.XGetFieldValue<UIReuseGrid>("_grid");
			_grid.m_Column = 8;
			_grid.m_cellWidth = (int)(_grid.m_cellWidth * SMALL_ORIGINAL6_RATIO);
			_grid.m_cellHeight = (int)(_grid.m_cellHeight * SMALL_ORIGINAL6_RATIO);
		}
		private static void GridItemsPatch_CharacterBook_Start_post(Panel_CharacterBook __instance) {
			if (!Conf.SimpleUI.Small_ItemWarehouse.Value) return;

			var _grid = __instance.XGetFieldValue<UIReuseGrid>("_grid");
			var m_cellList = _grid.XGetFieldValue<UIReuseScrollViewCell[]>("m_cellList");
			foreach (var cell in m_cellList) {
				cell.transform.localScale = new Vector3(SMALL_ORIGINAL6_RATIO, SMALL_ORIGINAL6_RATIO, SMALL_ORIGINAL6_RATIO);
			}
		}
		private static void GridItemsPatch_ItemInventory_Start_pre(Panel_ItemInventory __instance) {
			if (!Conf.SimpleUI.Small_ItemWarehouse.Value) return;

			var _gridItemList = __instance.XGetFieldValue<UIReuseGrid>("_gridItemList");
			_gridItemList.m_Column = 7;
			_gridItemList.m_cellWidth = (int)(_gridItemList.m_cellWidth * SMALL_ORIGINAL5_RATIO);
			_gridItemList.m_cellHeight = (int)(_gridItemList.m_cellHeight * SMALL_ORIGINAL5_RATIO);
		}
		private static void GridItemsPatch_ItemInventory_Start_post(Panel_ItemInventory __instance) {
			if (Conf.SimpleUI.Small_ItemWarehouse.Value) {
				var _gridItemList = __instance.XGetFieldValue<UIReuseGrid>("_gridItemList");
				var m_cellList = _gridItemList.XGetFieldValue<UIReuseScrollViewCell[]>("m_cellList");
				foreach (var cell in m_cellList) {
					cell.transform.localScale = new Vector3(SMALL_ORIGINAL5_RATIO, SMALL_ORIGINAL5_RATIO, SMALL_ORIGINAL5_RATIO);
				}
			}

			if (Conf.SimpleUI.EnterToSearch_ItemWarehouse.Value) {
				var _inputSearch = __instance.XGetFieldValue<UIInput>("_inputSearch");
				_inputSearch.onReturnKey = UIInput.OnReturnKey.Submit;
				_inputSearch.onSubmit.Add(new(() => {
					if (string.IsNullOrEmpty(_inputSearch.value)) {
						var ev = _inputSearch.transform.Find("BtnReset")?.gameObject.GetComponent<UIButton>()?.onClick;
						if (ev != null) EventDelegate.Execute(ev);
					}
					else {
						var ev = _inputSearch.transform.Find("BtnSearch")?.gameObject.GetComponent<UIButton>()?.onClick;
						if (ev != null) EventDelegate.Execute(ev);
					}
				}));
			}
		}
		private static void GridItemsPatch_ItemEquipInventory_Start_pre(Panel_ItemEquipInventory __instance) {
			if (!Conf.SimpleUI.Small_ItemSelection.Value) return;

			var _gridItemList = __instance.XGetFieldValue<UIReuseGrid>("_gridItemList");
			_gridItemList.m_Column = 7;
			_gridItemList.m_cellWidth = (int)(_gridItemList.m_cellWidth * SMALL_ORIGINAL5_RATIO);
			_gridItemList.m_cellHeight = (int)(_gridItemList.m_cellHeight * SMALL_ORIGINAL5_RATIO);
		}
		private static void GridItemsPatch_ItemEquipInventory_Start_post(Panel_ItemEquipInventory __instance) {
			if (Conf.SimpleUI.Small_ItemSelection.Value) {
				var _gridItemList = __instance.XGetFieldValue<UIReuseGrid>("_gridItemList");
				var m_cellList = _gridItemList.XGetFieldValue<UIReuseScrollViewCell[]>("m_cellList");
				foreach (var cell in m_cellList) {
					cell.transform.localScale = new Vector3(SMALL_ORIGINAL5_RATIO, SMALL_ORIGINAL5_RATIO, SMALL_ORIGINAL5_RATIO);
				}
			}

			if (Conf.SimpleUI.EnterToSearch_ItemSelection.Value) {
				var _inputSearch = __instance.XGetFieldValue<UIInput>("_inputSearch");
				_inputSearch.onReturnKey = UIInput.OnReturnKey.Submit;
				_inputSearch.onSubmit.Add(new(() => {
					if (string.IsNullOrEmpty(_inputSearch.value)) {
						var ev = _inputSearch.transform.Find("BtnReset")?.gameObject.GetComponent<UIButton>()?.onClick;
						if (ev != null) EventDelegate.Execute(ev);
					}
					else {
						var ev = _inputSearch.transform.Find("BtnSearch")?.gameObject.GetComponent<UIButton>()?.onClick;
						if (ev != null) EventDelegate.Execute(ev);
					}
				}));
			}
		}
		private static void GridItemsPatch_ItemSelectInventory_Start_pre(Panel_ItemSelectInventory __instance) {
			if (!Conf.SimpleUI.Small_ItemSelection.Value) return;

			var _gridItemList = __instance.XGetFieldValue<UIReuseGrid>("_gridItemList");
			_gridItemList.m_Column = 8;
			_gridItemList.m_cellWidth = (int)(_gridItemList.m_cellWidth * SMALL_ORIGINAL6_RATIO);
			_gridItemList.m_cellHeight = (int)(_gridItemList.m_cellHeight * SMALL_ORIGINAL6_RATIO);
		}
		private static void GridItemsPatch_ItemSelectInventory_Start_post(Panel_ItemSelectInventory __instance) {
			if (Conf.SimpleUI.Small_ItemSelection.Value) {
				var _gridItemList = __instance.XGetFieldValue<UIReuseGrid>("_gridItemList");
				var m_cellList = _gridItemList.XGetFieldValue<UIReuseScrollViewCell[]>("m_cellList");
				foreach (var cell in m_cellList) {
					cell.transform.localScale = new Vector3(SMALL_ORIGINAL6_RATIO, SMALL_ORIGINAL6_RATIO, SMALL_ORIGINAL6_RATIO);
				}
			}

			if (Conf.SimpleUI.EnterToSearch_ItemSelection.Value) {
				var _inputSearch = __instance.XGetFieldValue<UIInput>("_inputSearch");
				_inputSearch.onReturnKey = UIInput.OnReturnKey.Submit;
				_inputSearch.onSubmit.Add(new(() => {
					if (string.IsNullOrEmpty(_inputSearch.value)) {
						var ev = _inputSearch.transform.Find("BtnReset")?.gameObject.GetComponent<UIButton>()?.onClick;
						if (ev != null) EventDelegate.Execute(ev);
					}
					else {
						var ev = _inputSearch.transform.Find("BtnSearch")?.gameObject.GetComponent<UIButton>()?.onClick;
						if (ev != null) EventDelegate.Execute(ev);
					}
				}));
			}
		}
		private static void GridItemsPatch_TempInventory_Start_pre(Panel_TempInventory __instance) {
			if (!Conf.SimpleUI.Small_TempInventory.Value) return;

			var _reUseGridPc = __instance.XGetFieldValue<UIReuseGrid>("_reUseGridPc");
			_reUseGridPc.m_Column = 8;
			_reUseGridPc.m_cellWidth = (int)(_reUseGridPc.m_cellWidth * SMALL_ORIGINAL6_RATIO);
			_reUseGridPc.m_cellHeight = (int)(_reUseGridPc.m_cellHeight * SMALL_ORIGINAL6_RATIO);

			var _reUseGridEquip = __instance.XGetFieldValue<UIReuseGrid>("_reUseGridEquip");
			_reUseGridEquip.m_Column = 8;
			_reUseGridEquip.m_cellWidth = (int)(_reUseGridEquip.m_cellWidth * SMALL_ORIGINAL6_RATIO);
			_reUseGridEquip.m_cellHeight = (int)(_reUseGridEquip.m_cellHeight * SMALL_ORIGINAL6_RATIO);
		}
		private static void GridItemsPatch_TempInventory_Start_post(Panel_TempInventory __instance) {
			if (!Conf.SimpleUI.Small_TempInventory.Value) return;

			{
				var _reUseGridPc = __instance.XGetFieldValue<UIReuseGrid>("_reUseGridPc");
				var m_cellList = _reUseGridPc.XGetFieldValue<UIReuseScrollViewCell[]>("m_cellList");
				foreach (var cell in m_cellList) {
					cell.transform.localScale = new Vector3(SMALL_ORIGINAL6_RATIO, SMALL_ORIGINAL6_RATIO, SMALL_ORIGINAL6_RATIO);
				}
			}
			{
				var _reUseGridEquip = __instance.XGetFieldValue<UIReuseGrid>("_reUseGridEquip");
				var m_cellList = _reUseGridEquip.XGetFieldValue<UIReuseScrollViewCell[]>("m_cellList");
				foreach (var cell in m_cellList) {
					cell.transform.localScale = new Vector3(SMALL_ORIGINAL6_RATIO, SMALL_ORIGINAL6_RATIO, SMALL_ORIGINAL6_RATIO);
				}
			}
		}
		private static void GridItemsPatch_Consumable_Start_pre(Panel_MaterialWarehouse __instance) {
			if (!Conf.SimpleUI.Small_Consumables.Value) return;

			var _reGrid = __instance.XGetFieldValue<UIReuseGrid>("_reGrid");

			_reGrid.m_Column = 7;
			_reGrid.m_cellWidth = (int)(_reGrid.m_cellWidth * SMALL_CONSUMABLE_RATIO);
			_reGrid.m_cellHeight = (int)(_reGrid.m_cellHeight * SMALL_CONSUMABLE_RATIO);
		}
		private static void GridItemsPatch_Consumable_Start_post(Panel_MaterialWarehouse __instance) {
			if (!Conf.SimpleUI.Small_Consumables.Value) return;

			var _reGrid = __instance.XGetFieldValue<UIReuseGrid>("_reGrid");

			var m_cellList = (UIReuseScrollViewCell[])_reGrid.GetType()
				.GetField("m_cellList", BindingFlags.NonPublic | BindingFlags.Instance)
				.GetValue(_reGrid);

			foreach (var cell in m_cellList) {
				cell.transform.localScale = new Vector3(SMALL_CONSUMABLE_RATIO, SMALL_CONSUMABLE_RATIO, SMALL_CONSUMABLE_RATIO);
			}
		}
		#endregion
		#endregion

		#region ListSorting
		#region Consumable List Sorting
		private static string[] ConsumableKeyList = null; // Cache
		private static void DataSortPatch_DataManager_List(DataManager __instance, ref List<ClientItemInfo> __result) {
			if (!Conf.SimpleUI.Sort_Consumables.Value) return;
			if (__result.Count == 0) return;

			var tableManager = (LoTableManagerClient)__instance.GetType()
				.GetField("_TableManager", BindingFlags.NonPublic | BindingFlags.Instance)
				.GetValue(__instance);

			if (ConsumableKeyList == null) {
				var table = tableManager._Table_ItemConsumable;
				ConsumableKeyList = table.Keys.ToArray();
			}

			__result.Sort((x, y) => Array.IndexOf(ConsumableKeyList, x.ItemKeyString) - Array.IndexOf(ConsumableKeyList, y.ItemKeyString));
		}
		#endregion

		#region Equipment List Sorting, Exclusive First
		private static Comparison<IReuseCellData> EquipSort_Comparer_Grade = (a, b) => {
			bool valid(string k) => !string.IsNullOrEmpty(k) && k != "0";
			var invert = -SingleTon<GameManager>.Instance.InvertSort;

			var _a = a as ItemCellInvenItem;
			var _b = b as ItemCellInvenItem;
			var c0a = valid(_a.itemInfo.TableItemEquip.PCLimit);
			var c0b = valid(_b.itemInfo.TableItemEquip.PCLimit);
			if (c0a != c0b) {
				if (c0a) return -1;
				return 1;
			}

			var c1 = a.GetGrade() - b.GetGrade();
			if (c1 != 0) return c1 * invert;

			var c2 = string.Compare(a.GetName(), b.GetName(), Common.GetCultureInfo(), CompareOptions.StringSort);
			if (c2 != 0) return c2;

			var c3 = a.GetLevel() - b.GetLevel();
			if (c3 != 0) return c3 * invert;

			var c4 = a.GetTargetType() - b.GetTargetType();
			if (c4 != 0) return c4 * invert;

			var c5 = (int)((long)a.GetPCID() - (long)b.GetPCID());
			if (c5 != 0) return c5 * invert;

			return 0;
		};
		private static Comparison<IReuseCellData> EquipSort_Comparer_EnchantLevel = (a, b) => {
			bool valid(string k) => !string.IsNullOrEmpty(k) && k != "0";
			var invert = -SingleTon<GameManager>.Instance.InvertSort;

			var _a = a as ItemCellInvenItem;
			var _b = b as ItemCellInvenItem;
			var c0a = valid(_a.itemInfo.TableItemEquip.PCLimit);
			var c0b = valid(_b.itemInfo.TableItemEquip.PCLimit);
			if (c0a != c0b) {
				if (c0a) return -1;
				return 1;
			}

			var c3 = a.GetLevel() - b.GetLevel();
			if (c3 != 0) return c3 * invert;

			var c1 = a.GetGrade() - b.GetGrade();
			if (c1 != 0) return c1 * invert;

			var c4 = a.GetTargetType() - b.GetTargetType();
			if (c4 != 0) return c4 * invert;

			var c2 = string.Compare(a.GetName(), b.GetName(), Common.GetCultureInfo(), CompareOptions.StringSort);
			if (c2 != 0) return c2;

			var c5 = (int)((long)a.GetPCID() - (long)b.GetPCID());
			if (c5 != 0) return c5 * invert;

			return 0;
		};
		private static Comparison<IReuseCellData> EquipSort_Comparer_GetTime = (a, b) => {
			bool valid(string k) => !string.IsNullOrEmpty(k) && k != "0";
			var invert = -SingleTon<GameManager>.Instance.InvertSort;

			var _a = a as ItemCellInvenItem;
			var _b = b as ItemCellInvenItem;
			var c0a = valid(_a.itemInfo.TableItemEquip.PCLimit);
			var c0b = valid(_b.itemInfo.TableItemEquip.PCLimit);
			if (c0a != c0b) {
				if (c0a) return -1;
				return 1;
			}

			var c6 = (int)((long)a.GetGetTime() - (long)b.GetGetTime());
			if (c6 != 0) return c6 * invert;

			var c1 = a.GetGrade() - b.GetGrade();
			if (c1 != 0) return c1 * invert;

			var c3 = a.GetLevel() - b.GetLevel();
			if (c3 != 0) return c3 * invert;

			var c2 = string.Compare(a.GetName(), b.GetName(), Common.GetCultureInfo(), CompareOptions.StringSort);
			if (c2 != 0) return c2;

			return 0;
		};
		private static Comparison<IReuseCellData> EquipSort_Comparer_Name = (a, b) => {
			bool valid(string k) => !string.IsNullOrEmpty(k) && k != "0";
			var invert = -SingleTon<GameManager>.Instance.InvertSort;

			var _a = a as ItemCellInvenItem;
			var _b = b as ItemCellInvenItem;
			var c0a = valid(_a.itemInfo.TableItemEquip.PCLimit);
			var c0b = valid(_b.itemInfo.TableItemEquip.PCLimit);
			if (c0a != c0b) {
				if (c0a) return -1;
				return 1;
			}

			var c2 = string.Compare(a.GetName(), b.GetName(), Common.GetCultureInfo(), CompareOptions.StringSort);
			if (c2 != 0) return c2;

			var c3 = a.GetLevel() - b.GetLevel();
			if (c3 != 0) return c3 * invert;

			var c5 = (int)((long)a.GetPCID() - (long)b.GetPCID());
			if (c5 != 0) return c5 * invert;

			return 0;
		};

		private static bool EquipSort_Patch_Grade(FilterItem __instance, GameObject lbl) {
			if (!Conf.SimpleUI.Sort_Equips_ExclusiveFirst.Value) return true;

			__instance.XGetMethodVoid<Comparison<IReuseCellData>>("Sorting")?.Invoke(EquipSort_Comparer_Grade);
			__instance.XGetFieldValue<UILabel>("_lblSort").text = lbl.GetComponent<UILabel>().text;
			return false;
		}
		private static bool EquipSort_Patch_EnchantLevel(FilterItem __instance, GameObject lbl) {
			if (!Conf.SimpleUI.Sort_Equips_ExclusiveFirst.Value) return true;

			__instance.XGetMethodVoid<Comparison<IReuseCellData>>("Sorting")?.Invoke(EquipSort_Comparer_EnchantLevel);
			__instance.XGetFieldValue<UILabel>("_lblSort").text = lbl.GetComponent<UILabel>().text;
			return false;
		}
		private static bool EquipSort_Patch_GetTime(FilterItem __instance, GameObject lbl) {
			if (!Conf.SimpleUI.Sort_Equips_ExclusiveFirst.Value) return true;

			__instance.XGetMethodVoid<Comparison<IReuseCellData>>("Sorting")?.Invoke(EquipSort_Comparer_GetTime);
			__instance.XGetFieldValue<UILabel>("_lblSort").text = lbl.GetComponent<UILabel>().text;
			return false;
		}
		private static bool EquipSort_Patch_Name(FilterItem __instance, GameObject lbl) {
			if (!Conf.SimpleUI.Sort_Equips_ExclusiveFirst.Value) return true;

			__instance.XGetMethodVoid<Comparison<IReuseCellData>>("Sorting")?.Invoke(EquipSort_Comparer_Name);
			__instance.XGetFieldValue<UILabel>("_lblSort").text = lbl.GetComponent<UILabel>().text;
			return false;
		}
		private static void EquipSort_FilterSetting_post(FilterItem __instance) {
			if (!Conf.SimpleUI.Sort_Equips_ExclusiveFirst.Value) return;

			// No sorting
			if (__instance.XGetFieldValue<FilterItemOption>("_filterOption") == FilterItemOption.NotUseSort) return;

			var _toggleInfo = __instance.XGetFieldValue<ItemToggleInfo>("_toggleInfo");
			var _itemSortFunc = new Comparison<IReuseCellData>[] { // custom comparers
				EquipSort_Comparer_Grade,
				EquipSort_Comparer_EnchantLevel,
				EquipSort_Comparer_GetTime,
				EquipSort_Comparer_Name
			};
			__instance.XGetFieldValue<UIReuseGrid>("_gridItemList").onCustomSort = _itemSortFunc[_toggleInfo.Sort];
			__instance.RefreshItemList();
		}
		#endregion

		#region Sort by XXX
		private static readonly (string id, string name, Comparison<IReuseCellData> fn)[] Patch_SortBy_Extra_List = [
			("Name",  "이름",      CharSort_Comparer_Name),
			("Group", "소속 부대", CharSort_Comparer_GroupName),
			("Links", "링크 수",   CharSort_Comparer_Links),
		];

		private static void Inject_SortByXXX_pre(Panel_BasePc __instance) {
			if (!Conf.SimpleUI.Use_SortBy_Extra.Value) return;

			var goSortPanel = (GameObject)__instance.GetType()
				.GetField("_goSortPanel", BindingFlags.Instance | BindingFlags.NonPublic)?
				.GetValue(__instance);
			if (goSortPanel == null) {
				Plugin.Logger.LogWarning("[Symphony::SimpleUI] Failed to find SortPanel");
				return;
			}

			var menu = goSortPanel.transform.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "Menu");
			if (menu == null) {
				Plugin.Logger.LogWarning("[Symphony::SimpleUI] Failed to find Menu on SortPanel");
				return;
			}

			var elCount = menu.childCount;
			for (var i = 0; i < elCount; i++) {
				var e = menu.GetChild(i);
				//e.localPosition = e.localPosition - new Vector3(0, -111, 0);
				var c1 = e.GetComponentsInChildren<UIWidget>(true);
				foreach (var c in c1) c.width -= 80;

				var c2 = e.GetComponentsInChildren<BoxCollider>(true);
				foreach (var c in c2) c.size -= new Vector3(80f, 0f);

				var c3 = e.GetComponentsInChildren<UILabel>(true);
				foreach (var c in c3) c.width += 20;

				e.transform.localPosition += new Vector3(40f, 0f);
			}

			var els = menu.GetComponentsInChildren<Transform>(true);

			var _sep = els.FirstOrDefault(x => x.name == "DecoSp01");
			if (_sep == null) {
				Plugin.Logger.LogWarning("[Symphony::SimpleUI] Failed to find Separator on SortPanel Menu");
				return;
			}

			var _btn = els.FirstOrDefault(x => x.name == "Grade");
			if (_btn == null) {
				Plugin.Logger.LogWarning("[Symphony::SimpleUI] Failed to find Grade button on SortPanel Menu");
				return;
			}

			var buttonOffset = new Vector3(
				_btn.GetComponentInChildren<UISprite>(true).width + 10f,
				0f
			);

			var _toggleSort = __instance.XGetFieldValue<UIToggle[]>("_toggleSort").ToList();
			foreach (var ex in Patch_SortBy_Extra_List) {
				var sep = GameObject.Instantiate(_sep.gameObject);
				sep.name = $"DecoSp_{ex.id}";
				sep.transform.SetParent(_sep.parent);
				sep.transform.localPosition = _sep.localPosition - buttonOffset;
				sep.transform.localScale = Vector3.one;

				var btn = GameObject.Instantiate(_btn.gameObject);
				btn.name = ex.id;
				btn.transform.SetParent(_btn.parent);
				btn.transform.localPosition = _btn.localPosition - buttonOffset;
				btn.transform.localScale = Vector3.one;

				btn.GetComponentsInChildren<UILocalize>(true).ToList().ForEach(DestroyImmediate);

				var lbl = btn.GetComponentsInChildren<UILabel>(true);
				foreach (var lb in lbl) lb.text = ex.name;

				var btnOff = btn.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "btn_OFF");
				var uiButton = btnOff.GetComponent<UIButton>();
				uiButton.onClick.Clear();
				uiButton.onClick.Add(new(() => {
					void OnSort(Panel_Base instance, UILabel lbl) {
						if (instance == null) {
							Plugin.Logger.LogWarning("[Symphony::SimpleUI] instance is null");
							return;
						}

						var Sorting = instance.XGetMethodVoid<Comparison<IReuseCellData>>("Sorting");
						if (Sorting == null) {
							Plugin.Logger.LogWarning("[Symphony::SimpleUI] Failed to find Sorting method");
							return;
						}
						Sorting(ex.fn);

						var label = instance.XGetFieldValue<UILabel>("_lblSort");
						if (label != null) label.text = lbl?.text ?? ex.name;
					}

					try {
						var lbl = btnOff.GetComponentInChildren<UILabel>(true);
						OnSort(__instance, lbl);
					} catch (Exception e) {
						Plugin.Logger.LogError(e);
					}
				}));

				_toggleSort.Add(btn.GetComponentInChildren<UIToggle>(true));

				buttonOffset += new Vector3(0, 72, 0);
			}
			__instance.XSetFieldValue("_toggleSort", _toggleSort.ToArray());
		}
		private static void Inject_SortByXXX_post(Panel_BasePc __instance) {
			if (!Conf.SimpleUI.Use_SortBy_Extra.Value) return;

			var _charSortFunc = __instance.XGetFieldValue<Comparison<IReuseCellData>[]>("_charSortFunc");
			if (_charSortFunc != null) {
				var charSortFunc = _charSortFunc.ToList();
				foreach (var ex in Patch_SortBy_Extra_List)
					charSortFunc.Add(ex.fn);
				__instance.XSetFieldValue("_charSortFunc", charSortFunc.ToArray());
			}
		}

		static int CharSort_Comparer_Name(IReuseCellData a, IReuseCellData b) {
			if (a.IsFirst() && !b.IsFirst()) return -1;
			if (!a.IsFirst() && b.IsFirst()) return 1;
			if (a.IsLast() && !b.IsLast()) return 1;
			if (!a.IsLast() && b.IsLast()) return -1;

			if (string.Compare(a.GetName(), b.GetName(), Common.GetCultureInfo(), CompareOptions.StringSort) > 0)
				return -SingleTon<GameManager>.Instance.InvertSort;

			if (string.Compare(a.GetName(), b.GetName(), Common.GetCultureInfo(), CompareOptions.StringSort) < 0)
				return SingleTon<GameManager>.Instance.InvertSort;

			return a.GetPCID().CompareTo(b.GetPCID());
		}
		static int CharSort_Comparer_GroupName(IReuseCellData a, IReuseCellData b) {
			if (a.IsFirst() && !b.IsFirst()) return -1;
			if (!a.IsFirst() && b.IsFirst()) return 1;
			if (a.IsLast() && !b.IsLast()) return 1;
			if (!a.IsLast() && b.IsLast()) return -1;

			var _a = SingleTon<DataManager>.Instance.GetTableCharCollection(
				SingleTon<DataManager>.Instance.GetMyPCClient(
					a.GetPCID()
				).GetTablePC().Key
			);
			var _b = SingleTon<DataManager>.Instance.GetTableCharCollection(
				SingleTon<DataManager>.Instance.GetMyPCClient(
					b.GetPCID()
				).GetTablePC().Key
			);
			if (_a != null && _b != null) {
				var __a = SingleTon<DataManager>.Instance.GetTableTroopCategory(_a.Troop_Category).Squad_Name.Localize();
				var __b = SingleTon<DataManager>.Instance.GetTableTroopCategory(_b.Troop_Category).Squad_Name.Localize();

				if (string.Compare(__a, __b, Common.GetCultureInfo(), CompareOptions.StringSort) > 0)
					return -SingleTon<GameManager>.Instance.InvertSort;
				if (string.Compare(__a, __b, Common.GetCultureInfo(), CompareOptions.StringSort) < 0)
					return SingleTon<GameManager>.Instance.InvertSort;
			}
			else if (_a == null && _b == null) {
				// pass through
			}
			else if (_a == null)
				return 1; // module should be last (even inverted)
			else if (_b == null)
				return -1;

			if (string.Compare(a.GetName(), b.GetName(), Common.GetCultureInfo(), CompareOptions.StringSort) > 0)
				return -SingleTon<GameManager>.Instance.InvertSort;
			if (string.Compare(a.GetName(), b.GetName(), Common.GetCultureInfo(), CompareOptions.StringSort) < 0)
				return SingleTon<GameManager>.Instance.InvertSort;

			return a.GetPCID().CompareTo(b.GetPCID());
		}
		static int CharSort_Comparer_Links(IReuseCellData a, IReuseCellData b) {
			if (a.IsFirst() && !b.IsFirst()) return -1;
			if (!a.IsFirst() && b.IsFirst()) return 1;
			if (a.IsLast() && !b.IsLast()) return 1;
			if (!a.IsLast() && b.IsLast()) return -1;

			var _a = SingleTon<DataManager>.Instance.GetMyPCClient(a.GetPCID()).CoreState.Sum();
			var _b = SingleTon<DataManager>.Instance.GetMyPCClient(b.GetPCID()).CoreState.Sum();

			if (_a < _b)
				return -SingleTon<GameManager>.Instance.InvertSort;
			else if (_a > _b)
				return SingleTon<GameManager>.Instance.InvertSort;

			if (string.Compare(a.GetName(), b.GetName(), Common.GetCultureInfo(), CompareOptions.StringSort) > 0)
				return -SingleTon<GameManager>.Instance.InvertSort;
			if (string.Compare(a.GetName(), b.GetName(), Common.GetCultureInfo(), CompareOptions.StringSort) < 0)
				return SingleTon<GameManager>.Instance.InvertSort;

			return a.GetPCID().CompareTo(b.GetPCID());
		}
		#endregion
		#endregion

		#region CharacterDetail
		#region NextPre
		private static void Patch_CharacterDetail_NextPre(Panel_CharacterDetails __instance) {
			if (!Conf.SimpleUI.Use_CharacterDetail_NextPrev.Value) return;
			if (SingleTon<GameManager>.Instance.CharacterDetailOpeType != 1) return; // From Warehouse

			var _list = SingleTon<DataManager>.Instance.GetAllPc();
			var toggles = NativeSingleton<ToggleManager>.Instance.Char_Lobby;

			bool IsFilterGrade(ClientPcInfo pc) => toggles.Grade[pc.Grade - 2];
			bool IsFilterActorClass(ClientPcInfo pc) => toggles.Type[pc.PCTable.ActorClassType];
			bool IsFilterRoleType(ClientPcInfo pc) => toggles.Role[pc.PCTable.RoleType];
			bool IsFilterBodyType(ClientPcInfo pc) => toggles.Body[pc.PCTable.ActorBodyType];
			bool IsFilterExtra(ClientPcInfo pc) => CharacterFilter.IsMatch(CharacterFilter.WarehouseState, pc);

			Comparison<IReuseCellData> sortFunc = toggles.Sort switch {
				0 => Common.SortGrade,
				1 => Common.SortLevel,
				2 => Common.SortAtt,
				3 => Common.SortHp,
				4 => Common.SortDef,
				5 => Common.SortApply,
				6 => Common.SortEvade,
				7 => Common.SortCri,
				8 => Common.SortActivePoint,
				9 => Common.SortFavor,
				10 => Common.SortGetTime,
				11 => Common.SortMarriage,
				_ => null
			};
			if (sortFunc == null && Conf.SimpleUI.Use_SortBy_Extra.Value) {
				sortFunc = toggles.Sort switch {
					12 => CharSort_Comparer_Name,
					13 => CharSort_Comparer_GroupName,
					14 => CharSort_Comparer_Links,
					_ => null
				};
			}
			if (sortFunc == null) {
				Plugin.Logger.LogInfo($"[Symphony::SimpleUI] Unable to find Sort function, value was {toggles.Sort}");
				return; // No need to move
			}

			// Name search unavailable
			var _filtered = _list
				.Where(pc => !pc.IsModulePc() && (
					Experimental.AdvSearch.Active
						? Experimental.AdvSearch.Match(pc)
						: IsFilterGrade(pc) && IsFilterActorClass(pc) && IsFilterRoleType(pc) && IsFilterBodyType(pc) && IsFilterExtra(pc)
				))
				.Select(x => new ItemCellInvenCharacter {
					pcInfo = x,
					coreTargetPcInfo = x,
					IsCostView = false,
					IsCharUpGradeView = false,
					IsCoreStateView = true
				})
				.ToList();
			_filtered.Sort(sortFunc);
			var filtered = _filtered.ToArray();

			if (filtered.Length <= 1) {
				Plugin.Logger.LogInfo($"[Symphony::SimpleUI] Filtered unit list length was {filtered.Length}");
				return; // No need to move
			}

			var goPrev = __instance.XGetFieldValue<GameObject>("_goPcRight");
			goPrev.SetActive(true);

			var btnPrev = goPrev.GetComponentInChildren<UIButton>();
			btnPrev.onClick.Clear();
			btnPrev.onClick.Add(new(() => Patch_CharacterDetail_OnBtnNextPrev(__instance, filtered, -1)));

			var goNext = __instance.XGetFieldValue<GameObject>("_goPcLeft");
			goNext.SetActive(true);

			var btnNext = goNext.GetComponentInChildren<UIButton>();
			btnNext.onClick.Clear();
			btnNext.onClick.Add(new(() => Patch_CharacterDetail_OnBtnNextPrev(__instance, filtered, +1)));
		}
		private static void Patch_CharacterDetail_OnBtnNextPrev(
			Panel_CharacterDetails __instance, ItemCellInvenCharacter[] list, int offset
		) {
			__instance.XGetMethodVoid<Action>("SendReqSetSkin").Invoke(null);

			var cur = SingleTon<GameManager>.Instance.SelectPCID;
			var idx = Array.FindIndex(list, x => x.pcInfo.PCId == cur) - offset; // list are reversed
			if (idx < 0) idx = list.Length - 1;
			else if (idx >= list.Length) idx = 0;

			var to = list[idx];
			var fn = () => {
				__instance.XSetFieldValue("_selectPCID", to.pcInfo.PCId);
				SingleTon<GameManager>.Instance.SelectPCID = to.pcInfo.PCId;
				__instance.XGetMethodVoid("RefreshPCInfo").Invoke();
			};

			void HandlePacketResponsePcInfo(WebResponseState p) {
				var res = p as W2C_RESPONSE_PCINFO;
				__instance.ShowWaitMessage(show: false);
				if (InstantPanel.IsWait()) InstantPanel.Wait(show: false);

				EventManager.StopListening(__instance, 204u, HandlePacketResponsePcInfo);
				if (res.result.ErrorCode == 0) fn();
			}

			EventManager.StartListening(__instance, 204u, HandlePacketResponsePcInfo);
			SingleTon<DataManager>.Instance.RefreshPCInfo(to.pcInfo.PCId, new(() => {
				EventManager.StopListening(__instance, 204u, HandlePacketResponsePcInfo);
				fn();
			}));
		}
		#endregion

		#region Favorite
		private static void Patch_CharacterDetail_Favorite(Panel_CharacterDetails __instance) {
			if (!Conf.SimpleUI.Use_Character_Favorite.Value) return;

			var _SelectPCInfo = __instance.XGetFieldValue<ClientPcInfo>("_SelectPCInfo");
			var _goFavorMarriageIcon = __instance.XGetFieldValue<GameObject>("_goFavorMarriageIcon");
			if (_SelectPCInfo == null || _goFavorMarriageIcon == null) {
				Plugin.Logger.LogWarning("[Symphony::SimpleUI] Cannot get client PC info or source button from scene");
				return;
			}

			var go = GameObject.Instantiate(_goFavorMarriageIcon, _goFavorMarriageIcon.transform.parent, true);
			go.name = "Favorite";
			Destroy(go.transform.Find("BtnMarriageVoice")?.gameObject);

			go.SetActive(true);
			go.transform.localPosition = new Vector3(300f, 30f, 0f);
			//go.transform.localPosition += new Vector3(0f, -370f, 0f);

			var loc = go.GetComponentInChildren<UILocalize>();
			if (loc != null) {
				loc.enabled = false;
				Destroy(loc);
			}

			var lbl = go.GetComponentInChildren<UILabel>();
			if (lbl != null) lbl.text = "즐겨찾기";

			if(!go.TryGetComponent<UISprite>(out var sp) || !go.TryGetComponent<UIButton>(out var btn)) {
				Plugin.Logger.LogWarning("[Symphony::SimpleUI] Cannot get component, failed to add favorite feature on CharacterDetail");
				Destroy(go);
				return;
			}

			btn.normalSprite = Conf.SimpleUI.ChracterFavorites.Contains(_SelectPCInfo.PCId) ? "Bg_Star_Active_Y" : "Bg_Star_Empty";
			sp.spriteName = btn.normalSprite;

			btn.hoverSprite = null;
			btn.pressedSprite = null;

			btn.onClick.Clear();
			btn.onClick.Add(new EventDelegate(() => {
				var cont = Conf.SimpleUI.ChracterFavorites.Contains(_SelectPCInfo.PCId);
				if (cont)
					Conf.SimpleUI.ChracterFavorites.Remove(_SelectPCInfo.PCId);
				else
					Conf.SimpleUI.ChracterFavorites.Add(_SelectPCInfo.PCId);

				btn.normalSprite = !cont ? "Bg_Star_Active_Y" : "Bg_Star_Empty";
				sp.spriteName = btn.normalSprite;
			}));
		}
		private static bool IsDisassembleWarehouse(Panel_BasePc panel)
			=> panel is Panel_PcWarehouse
				&& panel.XGetFieldValue<Panel_PcWarehouse.WAREHOUSETYPE>("_invenType") == Panel_PcWarehouse.WAREHOUSETYPE.INVENTYPE_DIASSEMBLE;

		private static void Patch_PcWarehouse_SetDisassemble_Favorite(Panel_PcWarehouse __instance) {
			var _costToggle = __instance.XGetFieldValue<UIToggle>("_costToggle");
			var go = _costToggle?.transform.parent?.Find("FavoriteToggle");
			if (go != null) go.gameObject.SetActive(false);
		}
		private static void Patch_BasePc_Favorite(Panel_BasePc __instance) {
			if (!Conf.SimpleUI.Use_Character_Favorite.Value) return;
			if (IsDisassembleWarehouse(__instance)) return;

			var _costToggle = __instance.XGetFieldValue<UIToggle>("_costToggle");
			if (_costToggle == null) {
				Plugin.Logger.LogDebug("[Symphony::SimpleUI] Cannot find reference input objecet");
				return;
			}

			var go = GameObject.Instantiate(_costToggle.gameObject, _costToggle.transform.parent, true);
			go.name = "FavoriteToggle";
			go.transform.localPosition += new Vector3(300f, 0f, 0f);
			go.SetActive(true);

			if (!go.TryGetComponent<UIToggle>(out var toggle)) {
				Plugin.Logger.LogWarning("[Symphony::SimpleUI] Cannot get toggle from clone");
				Destroy(go);
				return;
			}

			var loc = toggle.GetComponentInChildren<UILocalize>();
			if (loc != null) {
				loc.enabled = false;
				Destroy(loc);
			}

			var lbl = toggle.GetComponentInChildren<UILabel>();
			if (lbl != null) lbl.text = "즐겨찾기만 표시";

			toggle.onChange.Clear();
			toggle.onChange.Add(new EventDelegate(() => {
				Conf.Cache.FavoriteOnly = toggle.value;
				__instance.ToogleChange();
			}));

			toggle.value = Conf.Cache.FavoriteOnly;
		}
		private static void Patch_BasePc_ToggleChange(Panel_BasePc __instance) {
			if (!Conf.SimpleUI.Use_Character_Favorite.Value || !Conf.Cache.FavoriteOnly) return;
			if (IsDisassembleWarehouse(__instance)) return; // Toggle hidden, do not filter

			var _reUseGrid = __instance.XGetFieldValue<UIReuseGrid>("_reUseGrid");
			if (_reUseGrid == null) {
				Plugin.Logger.LogWarning("[Symphony::SimpleUI] Cannot get reUseGrid");
				return;
			}

			var _listCurFilter = __instance.XGetFieldValue<List<ItemCellInvenCharacter>>("_listCurFilter");
			if (_listCurFilter == null) {
				Plugin.Logger.LogWarning("[Symphony::SimpleUI] Cannot get listCurFilter");
				return;
			}

			var lst = _reUseGrid.GetCellData();
			if (lst == null) return;
			lst.RemoveAll(x => !Conf.SimpleUI.ChracterFavorites.Contains(x.GetPCID()));

			_listCurFilter.Clear();
			_listCurFilter.AddRange(lst.Cast<ItemCellInvenCharacter>());

			_reUseGrid.UpdateAllCellData();
		}
		#endregion

		#region Better Stat Enchant
		private static void Patch_PCStatEnchant_Update(Panel_Workbench __instance) {
			var _listEnchantAddPoint = __instance.XGetFieldValue<List<int>>("_listEnchantAddPoint");

			for (var attr = 0; attr < _listEnchantAddPoint.Count; attr++) {
				if (_listEnchantAddPoint[attr] != 0) {
					__instance.XGetFieldValue<UIButton>("_btnPCEnchant").isEnabled = true;
					__instance.XGetFieldValue<UIButton>("_btnUndoAllocate").isEnabled = true;
				}
			}
		}

		private static bool Patch_PCStatEnchant_Minus(Panel_Workbench __instance, Transform pointName = null) {
			if (!Conf.SimpleUI.Use_BetterPCEnchant.Value) return true;

			var _enchantPcInfo = __instance.XGetFieldValue<ClientPcInfo>("_enchantPcInfo");
			if (_enchantPcInfo == null) return false;

			var statType = __instance.XGetFieldValue<ACTOR_ATTR_TYPE>("statType");
			if (pointName != null) {
				var _listActorAttr = __instance.XGetFieldValue<List<Panel_Workbench.ActorAttr>>("_listActorAttr");
				statType = (ACTOR_ATTR_TYPE)_listActorAttr.FindIndex(a => a.CheckIndex(pointName));
			}

			if (statType != ACTOR_ATTR_TYPE.NONE) {
				var iStatType = (int)statType;

				var _enchantMaxCount = __instance.XGetFieldValue<long>("_enchantMaxCount");
				var _listEnchantAddPoint = __instance.XGetFieldValue<List<int>>("_listEnchantAddPoint");
				_listEnchantAddPoint[iStatType]--;

				var pCEnchantAttrInfo = _enchantPcInfo.PCEnchantAttrInfoList.Find(p => p.AttrType == (byte)statType);
				var next = (pCEnchantAttrInfo?.EnchantAfterCount ?? 0) + _listEnchantAddPoint[iStatType];
				if (next < 0) {
					_listEnchantAddPoint[iStatType]++;
					__instance.XSetFieldValue("_isAutoCountPlus", false);
				}
				else {
					__instance.OnRefreshPCEnchant();
				}
			}

			__instance.XSetFieldValue("statType", statType);
			return false;
		}
		private static bool Patch_PCStatEnchant_Plus(Panel_Workbench __instance, Transform pointName = null) {
			if (!Conf.SimpleUI.Use_BetterPCEnchant.Value) return true;

			var _enchantPcInfo = __instance.XGetFieldValue<ClientPcInfo>("_enchantPcInfo");
			if (_enchantPcInfo == null) return false;

			var statType = __instance.XGetFieldValue<ACTOR_ATTR_TYPE>("statType");
			if (pointName != null) {
				var _listActorAttr = __instance.XGetFieldValue<List<Panel_Workbench.ActorAttr>>("_listActorAttr");
				statType = (ACTOR_ATTR_TYPE)_listActorAttr.FindIndex(a => a.CheckIndex(pointName));
			}

			if (statType != ACTOR_ATTR_TYPE.NONE) {
				var iStatType = (int)statType;

				var _enchantMaxCount = __instance.XGetFieldValue<long>("_enchantMaxCount");
				var _listEnchantAddPoint = __instance.XGetFieldValue<List<int>>("_listEnchantAddPoint");
				_listEnchantAddPoint[iStatType]++;

				var pCEnchantAttrInfo = _enchantPcInfo.PCEnchantAttrInfoList.Find(p => p.AttrType == (byte)statType);
				var next = (pCEnchantAttrInfo?.EnchantAfterCount ?? 0) + _listEnchantAddPoint[iStatType];
				if (next > _enchantPcInfo.GetMaxStatAttr() || _enchantMaxCount == 0L) {
					_listEnchantAddPoint[iStatType]--;
					__instance.XSetFieldValue("_isAutoCountPlus", false);
				}
				else 
					__instance.OnRefreshPCEnchant();
			}

			__instance.XSetFieldValue("statType", statType);
			return false;
		}

		private static bool Patch_PCStatEnchant_OK(Panel_Workbench __instance) {
			if (!Conf.SimpleUI.Use_BetterPCEnchant.Value) return true;

			IEnumerator Fn() {
				var pc = __instance.XGetFieldValue<ClientPcInfo>("_enchantPcInfo");
				var pcId = pc.PCId;
				var _listEnchantAddPoint = __instance.XGetFieldValue<List<int>>("_listEnchantAddPoint");

				var needReset = _listEnchantAddPoint.Any(x => x < 0);
				int attr(byte type) {
					var v = _listEnchantAddPoint[type];
					if (needReset)
						return (int)(pc.PCEnchantAttrInfoList.Find(x => x.AttrType == type)?.EnchantAfterCount ?? 0) + v;
					else
						return v;
				}

				var pCEnchantInfo = new PCEnchantInfo();
				pCEnchantInfo.AtkValue = attr(0);
				pCEnchantInfo.DefValue = attr(1);
				pCEnchantInfo.HPValue = attr(2) ;
				pCEnchantInfo.EvadeValue = attr(3);
				pCEnchantInfo.CriValue = attr(5);
				pCEnchantInfo.AccValue = attr(6);

				__instance.ShowWaitMessage(show: true);

				if (needReset) {
					Conf.Cache.Workbench_Awaiting = true;
					C2WPacket.Send_C2W_PCENCHANT_RESET(SingleTon<DataManager>.Instance.AccessToken, SingleTon<DataManager>.Instance.WID, pcId);
					yield return new WaitUntil(() => Conf.Cache.Workbench_Awaiting == false);
				}

				__instance.ShowWaitMessage(show: true);
				C2WPacket.Send_C2W_PC_ENCHANT(SingleTon<DataManager>.Instance.AccessToken, SingleTon<DataManager>.Instance.WID, pcId, pCEnchantInfo);
			}
			__instance.StartCoroutine(Fn());

			return false;
		}

		private static bool Patch_Workbench_HandlePacketPCEnchantReset(WebResponseState obj) {
			if (!Conf.SimpleUI.Use_BetterPCEnchant.Value) return true;

			if (Conf.Cache.Workbench_Awaiting) {
				Conf.Cache.Workbench_Awaiting = false;
				return false;
			}
			return true;
		}

		#endregion
		#endregion

		#region Workbench
		#region Preview Making
		private static void Patch_Preview_UnitMaking_Label(UIUnitMake __instance) {
			var p_label = __instance.GetComponentsInChildren<UILabel>().FirstOrDefault(x => x.gameObject.name == "Label_Preview");
			if (p_label != null) return;

			var lbl_src = __instance.XGetFieldValue<UILabel>("_lblMakingTime");

			var active = lbl_src.gameObject.activeSelf;
			lbl_src.gameObject.SetActive(true);

			{
				var lbl = GameObject.Instantiate(lbl_src.gameObject);
				lbl.name = "Label_Preview";
				lbl.transform.SetParent(lbl_src.transform.parent.parent.parent);
				lbl.transform.localScale = Vector3.one;
				lbl.transform.localPosition = lbl_src.transform.localPosition + new Vector3(280f, 0f, 0f);

				var label = lbl.GetComponent<UILabel>();
				label.height += 20;
				label.fontSize = 26;
				label.text = "";
			}
			{
				var lbl = GameObject.Instantiate(lbl_src.gameObject);
				lbl.name = "Label_Result_New";
				lbl.transform.SetParent(lbl_src.transform.parent.parent.parent);
				lbl.transform.localScale = Vector3.one;
				lbl.transform.localPosition = lbl_src.transform.localPosition + new Vector3(280f, -156f, 0f);

				var label = lbl.GetComponent<UILabel>();
				label.fontSize = 28;
				label.color = new Color(1f, 0.73f, 0.27f);
				label.text = "NEW !";
				label.enabled = false;
			}

			lbl_src.gameObject.SetActive(active);
		}
		private static void Patch_Preview_UnitMaking_Display(UIUnitMake __instance, PCMakingIngInfo makingInfo) {
			Patch_Preview_UnitMaking_Label(__instance);

			if (!Conf.SimpleUI.Use_CharacterMakingPreview.Value) {
				Patch_Preview_UnitMaking_Display_Clear(__instance);
				return;
			}

			var info = makingInfo;
			var label = __instance.GetComponentsInChildren<UILabel>().FirstOrDefault(x => x.gameObject.name == "Label_Preview");
			if (info == null) {
				if (label != null) label.text = "";
				return;
			}

			var pcMaking = SingleTon<DataManager>.Instance.TableLastOne?._TableManager?._Table_PCMaking;
			if (pcMaking == null) {
				if (label != null) label.text = string.Empty;
				return;
			}

			var scrapbook = SingleTon<DataManager>.Instance.GetCollectionHero();

			var units = pcMaking
				.Where(x => x.Value.PCMakingTime == (int)(info.EndTime - info.StartTime))
				.Select(x => x.Value.Key)
				.ToArray();
			var unitNames = string.Join(
				"\n",
				units.Select(x => (SingleTon<DataManager>.Instance.GetTablePC(x)?.Name ?? $"${x}").Localize())
			);
			if (label != null)
				label.text = unitNames;
			else
				Plugin.Logger.LogWarning($"[Symphony::SimpleUI] Workbench Unit Slot {info.SlotNo} result is {unitNames.Replace("\n", " / ")}, but label not found");

			var label_new = __instance.GetComponentsInChildren<UILabel>(true)
				.FirstOrDefault(x => x.gameObject.name == "Label_Result_New");

			if (units.All(x => !scrapbook.Contains(x))) { // all results are not in scrapbook
				if (label_new != null) {
					label_new.text = "NEW !";
					label_new.enabled = true;
				}
			}
			else if (units.Any(x => !scrapbook.Contains(x))) { // some result are not in scrapbook
				if (label_new != null) {
					label_new.text = "NEW ?";
					label_new.enabled = true;
				}
			}
			else { // all result are in scrapbook
				if (label_new != null)
					label_new.enabled = false;
			}
		}
		private static void Patch_Preview_UnitMaking_Display_Clear(UIUnitMake __instance) {
			Patch_Preview_UnitMaking_Label(__instance);

			var label = __instance.GetComponentsInChildren<UILabel>().FirstOrDefault(x => x.gameObject.name == "Label_Preview");
			if (label != null) label.text = "";

			var label_new = __instance.GetComponentsInChildren<UILabel>(true)
				.FirstOrDefault(x => x.gameObject.name == "Label_Result_New");
			if (label_new != null) label_new.enabled = false;
		}

		private static void Patch_Preview_EquipMaking_Label(UIEquipMake __instance) {
			var p_label = __instance.GetComponentsInChildren<UILabel>().FirstOrDefault(x => x.gameObject.name == "Label_Preview");
			if (p_label != null) return;

			var lbl_src = __instance.XGetFieldValue<UILabel>("_lblMakingTime");

			var active = lbl_src.gameObject.activeSelf;
			lbl_src.gameObject.SetActive(true);

			var lbl = GameObject.Instantiate(lbl_src.gameObject);
			lbl.name = "Label_Preview";
			lbl.transform.SetParent(lbl_src.transform.parent.parent.parent);
			lbl.transform.localScale = Vector3.one;
			lbl.transform.localPosition = lbl_src.transform.localPosition + new Vector3(280f, 0f, 0f);

			var label = lbl.GetComponent<UILabel>();
			label.height += 20;
			label.fontSize = 26;
			label.text = "";

			lbl_src.gameObject.SetActive(active);
		}
		private static void Patch_Preview_EquipMaking_Display(UIEquipMake __instance, EquipMakingIngInfo makingInfo) {
			Patch_Preview_EquipMaking_Label(__instance);

			if (!Conf.SimpleUI.Use_EquipMakingPreview.Value) {
				Patch_Preview_EquipMaking_Display_Clear(__instance);
				return;
			}

			var info = makingInfo;
			var label = __instance.GetComponentsInChildren<UILabel>().FirstOrDefault(x => x.gameObject.name == "Label_Preview");
			if (info == null) {
				if (label != null) label.text = "";
				return;
			}

			var eqMaking = SingleTon<DataManager>.Instance.TableLastOne?._TableManager?._Table_EquipMaking;
			if (eqMaking == null) {
				if (label != null) label.text = string.Empty;
				return;
			}

			var units = string.Join(
				"\n",
				eqMaking
					.Where(x => x.Value.EquipMakingTime == (int)(info.EndTime - info.StartTime))
					.Select(x => SingleTon<DataManager>.Instance.GetTableItemEquip(x.Value.Key)?.ItemName ?? $"${x.Value.Key}")
					.Select(x => x.Localize())
			);
			if (label != null)
				label.text = units;
			else
				Plugin.Logger.LogWarning($"[Symphony::SimpleUI] Workbench Equip Slot {info.SlotNo} result is {units}, but label not found");
		}
		private static void Patch_Preview_EquipMaking_Display_Clear(UIEquipMake __instance) {
			Patch_Preview_EquipMaking_Label(__instance);

			var label = __instance.GetComponentsInChildren<UILabel>().FirstOrDefault(x => x.gameObject.name == "Label_Preview");
			if (label != null) label.text = "";
		}
		#endregion

		#region Disassemble Select All Characters & Equips
		private static bool Disassemble_All_IsTargetPc(ClientPcInfo p)
			=> p.PCTable.Enchant_Exclusive == 0 && p.Level == 1 && !p.IsMarriagePc();
		private static bool Disassemble_All_IsTargetItem(ClientItemInfo e)
			=> e.TableItemEquip.Enchant_Exclusive == 0 && e.EnchantLevel == 0;

		private static void Patch_Disassemble_AllSelect_Char(Panel_PcWarehouse __instance) {
			if (!Conf.SimpleUI.Use_Disassemble_SelectAll_Character.Value) return;
			if (__instance.XGetFieldValue<byte>("_invenType") != (byte)3) return; // Panel_PcWarehouse.WAREHOUSETYPE

			// Copy button
			var btn_src = __instance.XGetFieldValue<ButtonChangeSupport>("_btnBSelect");
			if (btn_src == null) {
				Plugin.Logger.LogWarning("[Symphony::SimpleUI] Cannot find 'B Select' button");
				return;
			}

			var btnGroup = new ButtonChangeSupport();

			GameObject BuildButton(GameObject source, string name, Func<string, string> sourceLabel, string label, Action onClick) {
				source.SetActive(true); // to move and access components inactive button

				IEnumerator Reposition(UISprite a, UISprite b) {
					yield return null; // ensure run at next frame

					var yBtn = a.transform.parent.Find("btnDecision").transform.localPosition.y + 100f;
					a.SetRect(646f, yBtn, 152f, 90f);
					b.SetRect(808f, yBtn, 152f, 90f);
				}

				DestroyImmediate(source.GetComponentInChildren<UILocalize>(true));

				var deco = source.transform.Find("DecoSp").GetComponent<UISprite>();
				deco.width = 152;

				var lblSrc = source.GetComponentInChildren<UILabel>();
				lblSrc.text = sourceLabel?.Invoke(lblSrc.text) ?? lblSrc.text;
				lblSrc.fontSize = 28;

				var btn = GameObject.Instantiate(source, source.transform.parent);
				btn.name = name;

				var lbl = btn.GetComponentInChildren<UILabel>();
				lbl.text = label;

				var _btn = btn.GetComponent<UIButton>();
				if (_btn != null) {
					_btn.onClick.Clear();
					_btn.onClick.Add(new(() => onClick?.Invoke()));
				}

				__instance.StartCoroutine(Reposition(source.GetComponent<UISprite>(), btn.GetComponent<UISprite>()));

				return btn;
			}
			void UpdateList() {
				__instance.XGetFieldValue<UIReuseGrid>("_reUseGrid").UpdateAllCellData();
				__instance.XGetMethodVoid("RefreshTotalSelectBtn").Invoke();
			}

			btnGroup._enableBt = BuildButton(
				btn_src._enableBt,
				"AllSelectAll",
				(x) => x.Replace("B급", "B급\n"),
				"전체\n일괄 선택",
				() => {
					var _listCurFilter = __instance.XGetFieldValue<List<ItemCellInvenCharacter>>("_listCurFilter");
					var _listDisSelectedPc = __instance.XGetFieldValue<List<ClientPcInfo>>("_listDisSelectedPc");
					foreach (var item in _listCurFilter.FindAll(p => Disassemble_All_IsTargetPc(p.pcInfo))) {
						// Const.MAX_PC_DISASSEMBLE_CLIENT = byte.MaxValue
						if (!_listDisSelectedPc.Contains(item.pcInfo) && _listDisSelectedPc.Count >= byte.MaxValue) {
							__instance.ShowMessage(Localization.Get("818"));
							break;
						}

						item.IsSelect = true;
						if (!_listDisSelectedPc.Contains(item.pcInfo))
							_listDisSelectedPc.Add(item.pcInfo);
					}

					UpdateList();
				}
			);
			btnGroup._disableBt = BuildButton(
				btn_src._disableBt,
				"AllDisableAll",
				(x) => x.Replace("B급", "B급\n"),
				"전체\n일괄 해제",
				() => {
					var _listCurFilter = __instance.XGetFieldValue<List<ItemCellInvenCharacter>>("_listCurFilter");
					foreach (var item in _listCurFilter)
						item.IsSelect = false;

					var _listDisSelectedPc = __instance.XGetFieldValue<List<ClientPcInfo>>("_listDisSelectedPc");
					_listDisSelectedPc.Clear();

					UpdateList();
				}
			);
			btnGroup._bgBt = BuildButton(
				btn_src._bgBt,
				"NotFindAll",
				(x) => x.Replace("B급", "B급\n"),
				"전체\n일괄 선택",
				null
			);
			Disassemble_Char_All_Buttons = btnGroup;

			IEnumerator UpdateButton() {
				yield return null; // BuildButton.Reposition
				yield return null; // ensure after Reposition

				UpdateList();
			}
			__instance.StartCoroutine(UpdateButton());
		}
		private static void Patch_Disassemble_Char_RefreshTotalSelectBtn(Panel_PcWarehouse __instance) {
			var btnGroup = Disassemble_Char_All_Buttons;
			if (btnGroup == null) return;

			var _listDisSelectedPc = __instance.XGetFieldValue<List<ClientPcInfo>>("_listDisSelectedPc");
			var listAvailable = __instance.XGetFieldValue<List<ItemCellInvenCharacter>>("_listCurFilter")
				.FindAll(p => Disassemble_All_IsTargetPc(p.pcInfo) &&
					!_listDisSelectedPc.Contains(p.pcInfo)
				);
			var listSelected = _listDisSelectedPc.FindAll(Disassemble_All_IsTargetPc);

			if (listAvailable.Count == 0 && listSelected.Count == 0)
				btnGroup.ButtonAllDisable();
			else if (listAvailable.Count > 0)
				btnGroup.ButtonEnable();
			else
				btnGroup.ButtonDisable();
		}

		private static void Patch_Disassemble_AllSelect_Equip(Panel_ItemSelectInventory __instance) {
			if (!Conf.SimpleUI.Use_Disassemble_SelectAll_Equip.Value) return;
			if (__instance.XGetFieldValue<byte>("_invenType") != (byte)1) return; // Panel_ItemSelectInventory.INVENTYPE_EQUIP_DISASSEMBLE

			// Copy button
			var btn_src = __instance.XGetFieldValue<ButtonChangeSupport>("_btnBSelect");
			if (btn_src == null) {
				Plugin.Logger.LogWarning("[Symphony::SimpleUI] Cannot find 'B Select' button");
				return;
			}

			var btnGroup = new ButtonChangeSupport();

			GameObject BuildButton(GameObject source, string name, Func<string, string> sourceLabel, string label, Action onClick) {
				source.SetActive(true); // to move and access components inactive button

				IEnumerator Reposition(UISprite a, UISprite b) {
					yield return null; // ensure run at next frame

					var yBtn = a.transform.parent.Find("btnDecision").transform.localPosition.y + 110f;
					a.SetRect(-315f, yBtn, 152f, 100f);
					b.SetRect(-153f, yBtn, 152f, 100f);
				}

				DestroyImmediate(source.GetComponentInChildren<UILocalize>(true));

				var deco = source.transform.Find("DecoSp").GetComponent<UISprite>();
				deco.width = 152;

				var lblSrc = source.GetComponentInChildren<UILabel>();
				lblSrc.text = sourceLabel?.Invoke(lblSrc.text) ?? lblSrc.text;
				lblSrc.fontSize = 28;

				var btn = GameObject.Instantiate(source, source.transform.parent);
				btn.SetActive(true);
				btn.name = name;

				var lbl = btn.GetComponentInChildren<UILabel>();
				lbl.text = label;

				var _btn = btn.GetComponent<UIButton>();
				if (_btn != null) {
					_btn.onClick.Clear();
					_btn.onClick.Add(new(() => onClick?.Invoke()));
				}

				__instance.StartCoroutine(Reposition(source.GetComponent<UISprite>(), btn.GetComponent<UISprite>()));

				return btn;
			}
			void UpdateList() {
				__instance.XGetFieldValue<UIReuseGrid>("_gridItemList").UpdateAllCellData();
				__instance.XGetMethodVoid("RefreshTotalSelectBtn").Invoke();
			}

			btnGroup._enableBt = BuildButton(
				btn_src._enableBt,
				"AllSelectAll",
				(x) => x.Replace("B급", "B급\n"),
				"전체\n일괄 선택",
				() => {
					var _listCurFilter = __instance.XGetFieldValue<List<ItemCellInvenItem>>("_listCurFilter");
					var _listDisSelectedItem = __instance.XGetFieldValue<List<ClientItemInfo>>("_listDisSelectedItem");
					foreach (var item in _listCurFilter.FindAll(e => Disassemble_All_IsTargetItem(e.itemInfo))) {
						// Const.MAX_PC_DISASSEMBLE_CLIENT = byte.MaxValue
						if (!_listDisSelectedItem.Contains(item.itemInfo) && _listDisSelectedItem.Count >= byte.MaxValue) {
							__instance.ShowMessage(Localization.Get("819"));
							break;
						}

						item.IsSelect = true;
						if (!_listDisSelectedItem.Contains(item.itemInfo))
							_listDisSelectedItem.Add(item.itemInfo);
					}

					UpdateList();
				}
			);
			btnGroup._disableBt = BuildButton(
				btn_src._disableBt,
				"AllDisableAll",
				(x) => x.Replace("B급", "B급\n"),
				"전체\n일괄 해제",
				() => {
					var _listCurFilter = __instance.XGetFieldValue<List<ItemCellInvenItem>>("_listCurFilter");
					foreach (var item in _listCurFilter)
						item.IsSelect = false;

					var _listDisSelectedItem = __instance.XGetFieldValue<List<ClientItemInfo>>("_listDisSelectedItem");
					_listDisSelectedItem.Clear();

					UpdateList();
				}
			);
			btnGroup._bgBt = BuildButton(
				btn_src._bgBt,
				"NotFindAll",
				(x) => x.Replace("B급", "B급\n"),
				"전체\n일괄 선택",
				null
			);
			Disassemble_Equip_All_Buttons = btnGroup;

			IEnumerator UpdateButton() {
				yield return null; // BuildButton.Reposition
				yield return null; // ensure after Reposition

				UpdateList();
			}
			__instance.StartCoroutine(UpdateButton());
		}
		private static void Patch_Disassemble_Equip_RefreshTotalSelectBtn(Panel_ItemSelectInventory __instance) {
			var btnGroup = Disassemble_Equip_All_Buttons;
			if (btnGroup == null) return;

			var _listDisSelectedItem = __instance.XGetFieldValue<List<ClientItemInfo>>("_listDisSelectedItem");
			var listAvailable = __instance.XGetFieldValue<List<ItemCellInvenItem>>("_listCurFilter")
				.FindAll(e => Disassemble_All_IsTargetItem(e.itemInfo) &&
					!_listDisSelectedItem.Contains(e.itemInfo)
				);
			var listSelected = _listDisSelectedItem.FindAll(Disassemble_All_IsTargetItem);

			if (listAvailable.Count == 0 && listSelected.Count == 0)
				btnGroup.ButtonAllDisable();
			else if (listAvailable.Count > 0)
				btnGroup.ButtonEnable();
			else
				btnGroup.ButtonDisable();

			IEnumerator UpdateButton() {
				yield return null; // BuildButton.Reposition
				yield return null; // ensure after Reposition

				// Move at initial not work properly, so move buttons forcely
				var yBtn = btnGroup._disableBt.transform.parent.Find("btnDecision").transform.localPosition.y + 110f;
				btnGroup._disableBt.GetComponent<UISprite>()?.SetRect(-153f, yBtn, 152f, 100f);
				btnGroup._bgBt.GetComponent<UISprite>()?.SetRect(-153f, yBtn, 152f, 100f);
			}
			__instance.StartCoroutine(UpdateButton());
		}
		#endregion
		#endregion

		#region Composite
		#region Scrapbook Must Be Fancy
		private static IEnumerable<CodeInstruction> Patch_ScrapbookMBF_NoRotate(MethodBase original, IEnumerable<CodeInstruction> instructions) {
			Plugin.Logger.LogInfo("[Symphony::SimpleUI] Start to patch Panel_CharacterBookDetail.OnBtnView");

			var matcher = new CodeMatcher(instructions);
			matcher.MatchForward(false,
				/* TweenRotation.Begin(this._texPc.gameObject, 0.2f, Quaternion.Euler(0.0f, 0.0f, 90f)).SetOnFinished(new EventDelegate.Callback(this.change)); */
				new CodeMatch(OpCodes.Ldarg_0), // this
				new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Panel_CharacterBookDetail), "_texPc")), // ._texPc
				new CodeMatch(OpCodes.Callvirt, AccessTools.PropertyGetter(typeof(UIWidget), nameof(UIWidget.gameObject))), // .gameObject

				new CodeMatch(OpCodes.Ldc_R4, 0.2f), // 0.2f

				new CodeMatch(OpCodes.Ldc_R4, 0.0f), // 0.0f
				new CodeMatch(OpCodes.Ldc_R4, 0.0f), // 0.0f
				new CodeMatch(OpCodes.Ldc_R4, 90.0f), // 90.0f
				new CodeMatch(OpCodes.Call, AccessTools.Method(
					typeof(Quaternion),
					nameof(Quaternion.Euler),
					[typeof(float), typeof(float), typeof(float)]
				)), // Quaternion.Euler

				new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(TweenRotation), nameof(TweenRotation.Begin))), // TweenRotation.Begin

				new CodeMatch(OpCodes.Ldarg_0), // this
				new CodeMatch(OpCodes.Ldftn, AccessTools.Method(typeof(Panel_CharacterBookDetail), "change")), // .change

				new CodeMatch(OpCodes.Newobj), // new EventDelegate/Callback::.ctor
				new CodeMatch(OpCodes.Callvirt) // UITweener::SetOnFinished
			);

			if (matcher.IsInvalid) {
				Plugin.Logger.LogWarning("[Symphony::SimpleUI] Failed to patch Panel_CharacterBookDetail.OnBtnView, target instructions not found");
				return instructions;
			}

			matcher.Advance(6);

			// Change 90f to calling ScrapbookMBF_OnView_TweenRotate
			var new_inst = new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(SimpleUI), nameof(SimpleUI.ScrapbookMBF_OnView_TweenRotate)));
			new_inst.labels = matcher.Instruction.labels;
			matcher.RemoveInstruction();
			matcher.Insert(new_inst);

			return matcher.InstructionEnumeration();
		}
		private static IEnumerable<CodeInstruction> Patch_ScrapbookMBF_NoRotate_final(MethodBase original, IEnumerable<CodeInstruction> instructions) {
			Plugin.Logger.LogInfo("[Symphony::SimpleUI] Start to patch Panel_CharacterBookDetail.change");

			var matcher = new CodeMatcher(instructions);
			matcher.MatchForward(false,
				/* this._cameraModel.transform.localEulerAngles = new Vector3(0.0f, 0.0f, -90f); */
				new CodeMatch(OpCodes.Ldarg_0), // this
				new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Panel_CharacterBookDetail), "_cameraModel")), // ._cameraModel
				new CodeMatch(OpCodes.Callvirt, AccessTools.PropertyGetter(typeof(Component), "transform")), // .transform

				new CodeMatch(OpCodes.Ldc_R4, 0.0f), // 0.0f
				new CodeMatch(OpCodes.Ldc_R4, 0.0f), // 0.0f
				new CodeMatch(OpCodes.Ldc_R4, -90.0f), // -90.0f
				new CodeMatch(OpCodes.Newobj), // new Vector3::.ctor

				new CodeMatch(OpCodes.Callvirt, AccessTools.PropertySetter(typeof(Transform), nameof(Transform.localEulerAngles))) // .localEulerAngles =
			); ;

			if (matcher.IsInvalid) {
				Plugin.Logger.LogWarning("[Symphony::SimpleUI] Failed to patch Panel_CharacterBookDetail.change, target instructions not found");
				return instructions;
			}

			matcher.Advance(5);

			// Change -90f to calling ScrapbookMBF_OnView_TweenRotate_final
			var new_inst = new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(SimpleUI), nameof(SimpleUI.ScrapbookMBF_OnView_TweenRotate_final)));
			new_inst.labels = matcher.Instruction.labels;
			matcher.RemoveInstruction();
			matcher.Insert(new_inst);

			return matcher.InstructionEnumeration();
		}
		private static float ScrapbookMBF_OnView_TweenRotate() {
			if (!Conf.SimpleUI.Use_ScrapbookMustBeFancy.Value) return 90f;
			return 0f;
		}
		private static float ScrapbookMBF_OnView_TweenRotate_final() {
			if (!Conf.SimpleUI.Use_ScrapbookMustBeFancy.Value) return -90f;
			return 0f;
		}
		private static void ScrapbookMBF_ChangeButton(Panel_CharacterBookDetail __instance) {
			LazyInit();

			if (!Conf.SimpleUI.Use_ScrapbookMustBeFancy.Value) return;

			var _model = __instance.XGetFieldValue<GameObject>("_model");
			if (_model == null) {
				Plugin.Logger.LogWarning("[Symphony::SimpleUI] _model not found");
				return;
			}

			bool hasBg = new Func<bool>(() => {
				if (_model.TryGetComponent<ActorSpinePartsView>(out var aspv))
					return aspv.IsUseBg();
				else if (_model.TryGetComponent<ActorPartsView>(out var apv))
					return apv.IsUseBg();
				return false;
			}).Invoke();
			bool hasParts = new Func<bool>(() => {
				if (_model.TryGetComponent<ActorSpinePartsView>(out var aspv))
					return aspv.IsUseParts();
				else if (_model.TryGetComponent<ActorPartsView>(out var apv))
					return apv.IsUseParts();
				return false;
			}).Invoke();
			bool hasParts2 = new Func<bool>(() => {
				if (_model.TryGetComponent<ActorSpinePartsView>(out var aspv))
					return aspv.IsUseParts2();
				else if (_model.TryGetComponent<ActorPartsView>(out var apv))
					return apv.IsUseParts2();
				return false;
			}).Invoke();

			bool ToggleBG() {
				var active = false;
				if (_model.TryGetComponent<ActorSpinePartsView>(out var aspv)) {
					active = !aspv.IsBgActive();
					aspv.SetBgView(active);
				}
				else if (_model.TryGetComponent<ActorPartsView>(out var apv)) {
					active = !apv.IsBgActive();
					apv.SetBgView(active);
				}
				return active;
			}
			bool ToggleParts() {
				var active = false;
				if (_model.TryGetComponent<ActorSpinePartsView>(out var aspv)) {
					active = !aspv.IsPartsActive();
					aspv.SetPartsView(active);
				}
				else if (_model.TryGetComponent<ActorPartsView>(out var apv)) {
					active = !apv.IsPartsActive();
					apv.SetPartsView(active);
				}
				return active;
			}
			bool ToggleParts2() {
				var active = false;
				if (_model.TryGetComponent<ActorSpinePartsView>(out var aspv)) {
					active = !aspv.IsParts2Active();
					aspv.SetParts2View(active);
				}
				else if (_model.TryGetComponent<ActorPartsView>(out var apv)) {
					active = !apv.IsParts2Active();
					apv.SetParts2View(active);
				}
				return active;
			}

			var goBG = __instance.XGetFieldValue<GameObject>("_goModeChange");
			goBG.SetActive(hasBg);
			if (hasBg) {
				goBG.transform.localEulerAngles = new Vector3(0f, 0f, -90f);

				var sp = goBG.GetComponent<UISprite>();
				sp.atlas = asset_masterAtlas;

				var bgsp = goBG.transform.Find("GameObject")?.GetComponent<UISprite>();
				if (bgsp != null) bgsp.color = new Color(0f, 0f, 0f, 0.7373f);

				var btn = goBG.GetComponent<UIButton>();
				btn.normalSprite = "newui_Lobby_Icon_bg_on";
				btn.onClick.Clear();
				btn.onClick.Add(new(() => {
					var active = ToggleBG();
					btn.normalSprite = active ? "newui_Lobby_Icon_bg_on" : "newui_Lobby_Icon_bg_off";
				}));
			}

			var goProp1 = __instance.XGetFieldValue<GameObject>("_goScreenShot");
			goProp1.SetActive(hasParts);
			if (hasParts) {
				goProp1.transform.localEulerAngles = new Vector3(0f, 0f, -90f);

				var sp = goProp1.GetComponent<UISprite>();
				sp.atlas = asset_masterAtlas;

				var bgsp = goProp1.transform.Find("GameObject")?.GetComponent<UISprite>();
				if (bgsp != null) bgsp.color = new Color(0f, 0f, 0f, 0.7373f);

				var btn = goProp1.GetComponent<UIButton>();
				btn.normalSprite = hasParts2 ? "newui_Lobby_Icon_Props1_on" : "newui_Lobby_Icon_Props_on";
				btn.onClick.Clear();
				btn.onClick.Add(new(() => {
					var active = ToggleParts();
					btn.normalSprite = active
						? hasParts2 ? "newui_Lobby_Icon_Props1_on" : "newui_Lobby_Icon_Props_on"
						: hasParts2 ? "newui_Lobby_Icon_Props1_off" : "newui_Lobby_Icon_Props_off";
				}));
			}

			var goProp2 = __instance.XGetFieldValue<GameObject>("_goFacingCamera");
			goProp2.SetActive(hasParts2);
			if (hasParts2) {
				goProp2.transform.localEulerAngles = new Vector3(0f, 0f, -90f);

				var sp = goProp2.GetComponent<UISprite>();
				sp.atlas = asset_masterAtlas;

				var bgsp = goProp2.transform.Find("GameObject")?.GetComponent<UISprite>();
				if (bgsp != null) bgsp.color = new Color(0f, 0f, 0f, 0.7373f);

				var btn = goProp2.GetComponent<UIButton>();
				btn.normalSprite = "newui_Lobby_Icon_Props2_on";
				btn.onClick.Clear();
				btn.onClick.Add(new(() => {
					var active = ToggleParts2();
					btn.normalSprite = active
						? "newui_Lobby_Icon_Props2_on"
						: "newui_Lobby_Icon_Props2_off";
				}));
			}
		}

		private static void ScrapbookMBF_Skin_BGOnLoad(Panel_CharacterBookDetail __instance) {
			if (!Conf.SimpleUI.Use_ScrapbookMustBeFancy.Value) return;

			IEnumerator Fn() {
				yield return null;

				var _model = __instance.XGetFieldValue<GameObject>("_model");
				if (_model == null) {
					Plugin.Logger.LogWarning("[Symphony::SimpleUI] _model not found");
					yield break;
				}

				if (_model.TryGetComponent<ActorSpinePartsView>(out var aspv)) {
					if (aspv.IsUseBg())
						aspv.SetBgView(true);
				}
				else if (_model.TryGetComponent<ActorPartsView>(out var apv)) {
					if (apv.IsUseBg())
						apv.SetBgView(true);
				}
			}
			__instance.StartCoroutine(Fn());
		}
		private static void ScrapbookMBF_Model_BGOnLoad(Panel_CharacterBookDetail __instance, ref IEnumerator __result) {
			if (!Conf.SimpleUI.Use_ScrapbookMustBeFancy.Value) return;

			var orig = __result;
			IEnumerator Fn() {
				while (orig.MoveNext())
					yield return orig.Current;

				if (!Conf.SimpleUI.Use_ScrapbookMustBeFancy.Value) yield break;

				ScrapbookMBF_Skin_BGOnLoad(__instance);
			}
			__result = Fn();
		}
		private static void ScrapbookMBF_Start(Panel_CharacterBookDetail __instance) {
			if (!Conf.SimpleUI.Use_ScrapbookMustBeFancy.Value) return;

			var tex = __instance.XGetFieldValue<UITexture>("_texPc");
			if (tex == null) return;

			tex.fixedAspect = true;
		}
		#endregion

		#region Exchange: No messy hand
		private static void Patch_Exchange_HideSoldOut(Panel_ExShop __instance) {
			if (!Conf.SimpleUI.Use_Exchange_NoMessyHand.Value) return;

			__instance.XGetFieldValue<UIToggle>("_toggleSoldOutHide").value = true;
		}
		private static IEnumerable<CodeInstruction> Patch_Exchange_ConsumableList(MethodBase original, IEnumerable<CodeInstruction> instructions) {
			Plugin.Logger.LogInfo("[Symphony::SimpleUI] Start to patch Panel_ExShop.RefreshConsumableView");

			var matcher = new CodeMatcher(instructions);
			matcher.MatchForward(false,
				/* for (int index = 0; */
				new CodeMatch(OpCodes.Ldc_I4_0), // 0
				new CodeMatch(OpCodes.Stloc_S), // index =

				new CodeMatch(OpCodes.Br), // start of loop

				new CodeMatch(OpCodes.Ldloc_0), // start of body of loop
				new CodeMatch(OpCodes.Ldloc_S)
			);

			if (matcher.IsInvalid) {
				Plugin.Logger.LogWarning("[Symphony::SimpleUI] Failed to patch Panel_ExShop.RefreshConsumableView, target instructions not found");
				return instructions;
			}

			matcher.Insert(
				new CodeInstruction(OpCodes.Ldarg_0), // this
				new CodeInstruction(OpCodes.Ldloc_0), // clientItemInfoList
				new CodeInstruction(
					OpCodes.Call,
					AccessTools.Method(typeof(SimpleUI), nameof(SimpleUI.Patch_Exchange_ConsumableList_Filter))
				),
				new CodeInstruction(OpCodes.Stloc_0) // clientItemInfoList = [return of call]
			);

			return matcher.InstructionEnumeration();
		}
		private static List<ClientItemInfo> Patch_Exchange_ConsumableList_Filter(Panel_ExShop __instance, List<ClientItemInfo> list) {
			if (!Conf.SimpleUI.Use_Exchange_NoMessyHand.Value) return list;

			var IsEnableConsume = __instance.XGetMethod<Table_ExShop, bool>("IsEnableConsume");
			var IsHideSoldOut = __instance.XGetMethod<Table_ExShop, bool>("IsHideSoldOut");
			var shopItems = SingleTon<DataManager>.Instance.GetExShopData(
				__instance.XGetFieldValue<EXSHOP_CATEGORY>("_curCategory")
			)
				.Where(x => x.IsSale == 1 && IsEnableConsume.Invoke(x) && !IsHideSoldOut.Invoke(x))
				.SelectMany(x => x.NeedItem)
				.ToHashSet();

			var ret = new List<ClientItemInfo>();
			ret.AddRange(list.Where(x => shopItems.Contains(x.ItemKeyString)));
			return ret.ToList();
		}
		
		private static void Patch_Exchange_ShopPopup(Panel_ExShopBuyMsg __instance, Table_ExShop exShopData, Panel_ExShop panelExShop) {
			if (!Conf.SimpleUI.Use_Exchange_NoMessyHand.Value) return;

			if (exShopData.SellItemKeyString.StartsWith("Equip_")) return;

			var item = SingleTon<DataManager>.Instance.GetItem(exShopData.SellItemKeyString);
			if (item == null) return;

			var lbl = __instance.XGetFieldValue<UILabel>("_lblShopName");
			if (!lbl) return;

			lbl.text += $"  {Common.COLOR_BLUE}(x {item.StackCount.ToString("#,###")}){Common.COLOR_END}";
		}

		private static bool Patch_Exchange_ShopPopup_GetMaxCount(Panel_ExShopBuyMsg __instance, ref int __result) {
			if (!Conf.SimpleUI.Use_Exchange_NoMessyHand.Value) return true;

			var data = __instance.XGetFieldValue<Table_ExShop>("_exShopData");
			if (data == null) return true;

			if (data.Purchase_Limit20 == 1) {
				try {
					data.Purchase_Limit20 = 0;

					// call original without 20 limit
					__result = __instance.XGetMethod<int>("GetMaxCount")?.Invoke() ?? __result;
				} finally {
					data.Purchase_Limit20 = 1;
				}
				return false;
			}
			return true;
		}
		private static bool Patch_Exchange_ShopPopup_OnBtnBuy(Panel_ExShopBuyMsg __instance) {
			if (!Conf.SimpleUI.Use_Exchange_NoMessyHand.Value) return true;

			var data = __instance.XGetFieldValue<Table_ExShop>("_exShopData");
			var count = __instance.XGetFieldValue<int>("_buyCount");

			Conf.Cache.ExchangeCount = 0;
			if (
				!SingleTon<DataManager>.Instance.IsEqualShopVersion() ||
				!__instance.XGetFieldValue<bool>("_isEnableBuy") ||
				data == null || 
				data.Purchase_Limit20 == 0 ||
				count <= 20
			) 
				return true;

			SingleTon<GameManager>.Instance.ExShopBuyCount = count; // for message
			Conf.Cache.ExchangeCount = count;

			IEnumerator fn() {
				while (Conf.Cache.ExchangeCount > 0) {
					try {
						GameObject.FindAnyObjectByType<Panel_ExShop>()?.ShowWaitMessage(show: true);
					} catch { }

					var cnt = Math.Min(20, Conf.Cache.ExchangeCount);
					Conf.Cache.ExchangeAwaiting = true;
					C2WPacket.Send_C2W_EXSHOP_BUY(
						SingleTon<DataManager>.Instance.AccessToken,
						SingleTon<DataManager>.Instance.WID,
						data.Key,
						cnt,
						SingleTon<DataManager>.Instance.ClientShopVersion
					);

					yield return new WaitUntil(() => Conf.Cache.ExchangeAwaiting == false);
				}
			}
			// __instance will be destroyed after send buy packet
			SingleTon<DataManager>.Instance.StartCoroutine(fn());
			return false;
		}
		private static bool Patch_HandlePacketExShopBuy(WebResponseState obj) {
			if (!Conf.SimpleUI.Use_Exchange_NoMessyHand.Value) return true;
			if (!Conf.Cache.ExchangeAwaiting) return true;

			Conf.Cache.ExchangeCount = Math.Max(0, Conf.Cache.ExchangeCount - 20);
			Conf.Cache.ExchangeAwaiting = false;

			if (Conf.Cache.ExchangeCount == 0) return true; // target count reached
			return false;
		}
		#endregion

		#region Better Facility Inventory
		private static void BetterFacilityInventory_FacilityInstallation_NewMenuList(
			Panel_FacilityInstallation __instance,
			ref List<Table_Facility> __result
		) {
			if (!Conf.SimpleUI.Use_BetterFacilityInventory.Value) return;

			__result.Sort((a, b) => {
				var aName = a.Name.Localize();
				var bName = b.Name.Localize();

				var c1 = string.Compare(aName, bName, Common.GetCultureInfo(), CompareOptions.StringSort);
				if (c1 != 0) return c1;

				return a.Sort.CompareTo(b.Sort);
			});
		}
		private static void BetterFacilityInventory_FacilityInstallation_StorageMenuList(
			Panel_FacilityInstallation __instance,
			ref List<Table_Facility> __result
		) {
			if (!Conf.SimpleUI.Use_BetterFacilityInventory.Value) return;

			__result.Sort((a, b) => {
				var c1 = -a.Lv.CompareTo(b.Lv);
				if (c1 != 0) return c1;

				var aName = a.Name.Localize();
				var bName = b.Name.Localize();

				var c2 = string.Compare(aName, bName, Common.GetCultureInfo(), CompareOptions.StringSort);
				if (c2 != 0) return c2;

				return a.Sort.CompareTo(b.Sort);
			});
		}
		private static void BetterFacilityInventory_FacilityInstallCell_UpdateData(UIFacilityInstallCell __instance) {
			if (!Conf.SimpleUI.Use_BetterFacilityInventory.Value) return;

			// Decorate only the cell label, do not mutate shared Table_Facility data
			var data = __instance.XGetFieldValue<UIFacilityInstallCellData>("mCellData");
			if (data == null || data.type != Panel_FacilityInstallation.CategoryType.Storage) return;

			var table = data.table;
			var label = __instance.XGetFieldValue<UILabel>("kTitleLabel");
			if (table == null || label == null) return;

			label.text = $"{Common.COLOR_BLUE}Lv.{table.Lv}{Common.COLOR_END} {table.Name.Localize()}";
		}
		#endregion

		#region Give me back LivingStation navigation
		private static void GiveMeBackLivingStationNavigation_Start(Panel_LivingStation __instance) {
			if (!Conf.SimpleUI.Use_GiveMeBackLivingStationNavigation.Value) return;

			var backBtn = __instance.XGetFieldValue<GameObject>("kBackButton")?.transform;
			if(backBtn) backBtn.localPosition += new Vector3(-60f, 0f);

			var guide = __instance.XGetFieldValue<GameObject>("kFacilityGuideButton")?.transform;
			if(guide) guide.localPosition += new Vector3(160f, 0f);

			var navi = __instance.XGetFieldValue<GameObject>("_goNaviMenuParent");
			if(navi) navi.transform.localPosition += new Vector3(0f, -16f);
		}
		private static void GiveMeBackLivingStationNavigation_ShowBackMenu(Panel_LivingStation __instance) {
			if (!Conf.SimpleUI.Use_GiveMeBackLivingStationNavigation.Value) return;

			__instance.XGetFieldValue<GameObject>("_goNaviMenuParent")?.SetActive(true);
		}
		#endregion
		#endregion

		#region Benefit
		private static void BenefitDisplay_Normal(DataManager __instance, ref List<string> __result) {
			var set = new HashSet<string>(__result ?? []);

			var appends = Conf.SimpleUI.List_BenefitUnits_Normal.Value.Split(",", StringSplitOptions.RemoveEmptyEntries);
			foreach (var key in appends)
				set.Add(key);

			__result = set.ToList();
		}
		private static void BenefitDisplay_Final(DataManager __instance, ref List<string> __result) {
			var set = new HashSet<string>(__result ?? []);

			var appends = Conf.SimpleUI.List_BenefitUnits_Final.Value.Split(",", StringSplitOptions.RemoveEmptyEntries);
			foreach (var key in appends)
				set.Add(key);

			__result = set.ToList();
		}
		#endregion

		////////////////////////////////////////////////

		#region Squad Clear Button
		private static void Patch_Squad_Clear(Panel_SquadInfo __instance) {
			if (!Conf.SimpleUI.Use_Squad_Clear.Value) return;

			var btn_src = __instance.GetComponentsInChildren<UIButton>()
				.FirstOrDefault(x => x.name == "BtnPresetOn")?
				.gameObject;
			if (btn_src == null) return;

			var btn = GameObject.Instantiate<GameObject>(btn_src, btn_src.transform.parent);
			btn.name = "BtnClear";
			btn.transform.localPosition = btn_src.transform.localPosition - new Vector3(0f, 110f, 0f);
			btn.GetComponentInChildren<UILabel>().text = "CLEAR";
			btn.GetComponent<UISprite>().spriteName = "UI_Icon_SquadPreset_Trashcan";

			var _btn = btn.GetComponent<UIButton>();
			_btn.onClick.Clear();
			_btn.onClick.Add(new(() => {
				IEnumerator Fn() {
					var squadType = SingleTon<GameManager>.Instance.SquadType;
					var normalMasterSquad = SingleTon<DataManager>.Instance.GetUserInfo().MasterSquadIndex;

					var squad = SingleTon<DataManager>.Instance.GetCurrentSquad(squadType);
					var chars = squad.SquadSlotList // move leader to last of list
						.Where(r => r.PCId != 0 && r.PCId != squad.LeaderPCID)
						.Concat(squadType == GlobalDefines.SQUAD_TYPE.NORMAL && normalMasterSquad == squad.SquadIndex
							? [] // exclude leader for master squad
							: squad.SquadSlotList.Where(r => r.PCId == squad.LeaderPCID)
						)
						.ToArray();

					foreach (var chr in chars) {
						SquadClear_LastUnsetPC = 0;

						// FormationCharacterPick.OnPick
						MonoSingleton<SceneBase>.Instance.ShowWaitMessage(true);
						if (squadType == GlobalDefines.SQUAD_TYPE.NORMAL) {
							C2WPacket.Send_C2W_UNSET_PC_TO_SQUAD(
							SingleTon<DataManager>.Instance.AccessToken,
							SingleTon<DataManager>.Instance.WID,
							chr.PCId,
							squad.SquadIndex,
							SingleTon<DataManager>.Instance.GetSquadSlotNumber(chr.PCId, GlobalDefines.SQUAD_TYPE.NORMAL)
						);
						}
						else {
							C2WPacket.Send_C2W_INFINITEWAR_UNSET_PC_TO_SQUAD(
								SingleTon<DataManager>.Instance.AccessToken,
								SingleTon<DataManager>.Instance.WID,
								chr.PCId,
								squad.SquadIndex,
								SingleTon<DataManager>.Instance.GetSquadSlotNumber(chr.PCId, GlobalDefines.SQUAD_TYPE.INFINITE_WAR)
							);
						}

						var waitFor = chr.PCId;
						yield return new WaitUntil(() => SquadClear_LastUnsetPC == waitFor);
					}

					var selector = FindFirstObjectByType<UISquadInfoCreatureSelect>()?.gameObject;
					if (selector != null) Destroy(selector);
				}
				_btn.StartCoroutine(Fn());
			}));
		}
		private void HandlePacketUnsetPcToSquad(WebResponseState obj) {
			W2C_UNSET_PC_TO_SQUAD data = obj as W2C_UNSET_PC_TO_SQUAD;
			if (data.result.ErrorCode != 0) return;

			SquadClear_LastUnsetPC = data.result.PCID;
		}
		private void HandlePacketInfiniteWarUnsetPcToSquad(WebResponseState obj) {
			W2C_INFINITEWAR_UNSET_PC_TO_SQUAD data = obj as W2C_INFINITEWAR_UNSET_PC_TO_SQUAD;
			if (data.result.ErrorCode != 0) return;

			SquadClear_LastUnsetPC = data.result.PCID;
		}
		#endregion

		#region Scroll Acceleration
		private static void Accelerate_ScrollDelta(ref float delta) {
			if (Conf.SimpleUI.Use_AccelerateScrollDelta.Value)
				delta *= 3f;
		}
		private static void Accelerate_CameraPanDelta(ref float deltaTime) {
			if (Conf.SimpleUI.Use_AccelerateScrollDelta.Value)
				deltaTime *= 10f;
		}
		private static void Accelerate_CameraZoomDelta(ref float deltaTime) {
			if (Conf.SimpleUI.Use_AccelerateScrollDelta.Value)
				deltaTime *= -1f;
		}
		#endregion

		#region Invalidate UILabel after back from hiding Dialog Novel
		private static void Patch_UILabel_for_DialogNovel(Panel_DialogNovel __instance, ref IEnumerator __result) {
			if (!Conf.SimpleUI.Use_NovelDialog_LabelFix.Value) return;

			var r = __result;
			var panel = __instance;
			IEnumerator Fn() {
				while (r.MoveNext())
					yield return r.Current;

				yield return null; // ensure next frame

				var label = __instance.XGetFieldValue<UILabel>("_lblTalk");
				var text = __instance.XGetFieldValue<string>("currentTalk");
				label.text = text;
			}
			__result = Fn();
		}
		#endregion

		#region Scrollable Consumable Description
		private sealed class ConsumableDescriptionScrollMarker : MonoBehaviour {
			public float BaseLocalY;
			public float ViewHeight;
		}
		private static float Consumable_Description_GetCenterOffsetY(UILabel label, float viewHeight) {
			if (!label) return 0f;

			var b = NGUIMath.CalculateRelativeWidgetBounds(label.transform);
			var ch = Mathf.Max(0f, b.size.y);
			if (ch >= viewHeight) return 0f;

			return (viewHeight - ch) * 0.5f;
		}
		private static void Consumable_Description_RefreshLayout(UILabel label, UIScrollView sv) {
			if (!label || !sv) return;

			var marker = sv.GetComponent<ConsumableDescriptionScrollMarker>();
			if (marker == null) return;

			var tf = label.transform;
			var localPos = tf.localPosition;
			localPos.y = marker.BaseLocalY - Consumable_Description_GetCenterOffsetY(label, marker.ViewHeight);
			tf.localPosition = localPos;

			sv.ResetPosition();
		}
		private static void Consumable_Description_Patch(Panel_MaterialWarehouse __instance) {
			if (!Conf.SimpleUI.Use_ScrollableConsumableDescription.Value) return;

			UIScrollView WrapUILabel(UILabel el) {
				if (el == null) return null;

				var patched = el.GetComponentInParent<UIScrollView>();
				if (patched != null) return patched;

				var tf = el.transform;
				var p = tf.parent;
				if (p == null) return null;

				var pPanel = el.GetComponentInParent<UIPanel>();

				const int extraVisibleHeight = 100;
				var w = Mathf.Max(1, el.width);
				var originalHeight = Mathf.Max(1, el.height);
				var h = originalHeight + extraVisibleHeight;
				var pv = el.pivot;
				var oZ = tf.localPosition.z;

				Vector2 GetPivotOffset(UIWidget.Pivot pivot, float width, float height) {
					switch (pivot) {
						case UIWidget.Pivot.TopLeft:
							return new(width * 0.5f, -height * 0.5f);
						case UIWidget.Pivot.Top:
							return new(0f, -height * 0.5f);
						case UIWidget.Pivot.TopRight:
							return new(-width * 0.5f, -height * 0.5f);
						case UIWidget.Pivot.Left:
							return new(width * 0.5f, 0f);
						case UIWidget.Pivot.Center:
							return Vector2.zero;
						case UIWidget.Pivot.Right:
							return new(-width * 0.5f, 0f);
						case UIWidget.Pivot.BottomLeft:
							return new(width * 0.5f, height * 0.5f);
						case UIWidget.Pivot.Bottom:
							return new(0f, height * 0.5f);
						case UIWidget.Pivot.BottomRight:
							return new(-width * 0.5f, height * 0.5f);
						default:
							return Vector2.zero;
					}
				}

				var clipOffset = GetPivotOffset(pv, w, originalHeight);
				clipOffset.y -= extraVisibleHeight * 0.5f;

				var cont = new GameObject($"{el.name}_ScrollContainer");
				cont.layer = el.gameObject.layer;

				var contTf = cont.transform;
				contTf.SetParent(p);
				contTf.localPosition = tf.localPosition;
				contTf.localRotation = tf.localRotation;
				contTf.localScale = tf.localScale;
				contTf.SetSiblingIndex(tf.GetSiblingIndex());

				var svGo = new GameObject("ScrollView");
				svGo.layer = cont.layer;

				var svTf = svGo.transform;
				svTf.SetParent(contTf);
				svTf.localPosition = new Vector3(clipOffset.x, clipOffset.y, 0f);
				svTf.localRotation = Quaternion.identity;
				svTf.localScale = Vector3.one;

				var panel = svGo.AddComponent<UIPanel>();
				panel.depth = pPanel != null ? pPanel.depth + 1 : 0;
				panel.clipping = UIDrawCall.Clipping.SoftClip;
				panel.baseClipRegion = new Vector4(0f, 0f, w, h);

				var sv = svGo.AddComponent<UIScrollView>();
				sv.movement = UIScrollView.Movement.Vertical;
				sv.restrictWithinPanel = true;
				sv.disableDragIfFits = true;

				var marker = svGo.AddComponent<ConsumableDescriptionScrollMarker>();
				marker.BaseLocalY = -clipOffset.y;
				marker.ViewHeight = h;

				tf.SetParent(svTf, false);
				tf.localPosition = new Vector3(-clipOffset.x, marker.BaseLocalY, oZ);
				tf.localRotation = Quaternion.identity;
				tf.localScale = Vector3.one;

				var anchor = el.GetComponent<UIAnchor>();
				if (anchor != null)
					anchor.enabled = false;

				el.leftAnchor.target = null;
				el.rightAnchor.target = null;
				el.bottomAnchor.target = null;
				el.topAnchor.target = null;
				el.updateAnchors = UIRect.AnchorUpdate.OnEnable;
				el.ResetAnchors();

				el.overflowMethod = UILabel.Overflow.ResizeHeight;
				el.width = w;
				el.height = originalHeight;
				el.autoResizeBoxCollider = false;
				el.MarkAsChanged();
				el.ProcessText();
				el.Invalidate(false);
				el.CreatePanel();
				panel.SetDirty();

				var drag = new GameObject("DragArea");
				drag.layer = cont.layer;

				var dragTf = drag.transform;
				dragTf.SetParent(contTf);
				dragTf.localPosition = new Vector3(clipOffset.x, clipOffset.y, 0f);
				dragTf.localRotation = Quaternion.identity;
				dragTf.localScale = Vector3.one;

				var dragWidget = drag.AddComponent<UIWidget>();
				dragWidget.pivot = UIWidget.Pivot.Center;
				dragWidget.width = w;
				dragWidget.height = h;

				var collider = drag.AddComponent<BoxCollider>();
				collider.size = new Vector3(w, h, 1f);
				collider.center = Vector3.zero;

				var dragView = drag.AddComponent<UIDragScrollView>();
				dragView.scrollView = sv;

				Consumable_Description_RefreshLayout(el, sv);
				return sv;
			}

			var desc = __instance.XGetFieldValue<UILabel>("_lblItemDesc");
			if (!desc) {
				Plugin.Logger.LogWarning("_lblItemDesc not found");
				return;
			}

			var sv = WrapUILabel(desc);
				Plugin.Logger.LogWarning("patched Scrollview");
			Patch_MaterialWarehouse_ListItem_OnClick(__instance, sv);
		}
		private static void Consumable_Description_Patch_RefreshData(Panel_MaterialWarehouse __instance) {
			var desc = __instance.XGetFieldValue<UILabel>("_lblItemDesc");
			if (!desc) {
				Plugin.Logger.LogWarning("_lblItemDesc not found");
				return;
			}

			var sv = desc.GetComponentInParent<UIScrollView>();
			if (!sv) {
				Plugin.Logger.LogWarning("ScrollView not found");
				return;
			}

			Patch_MaterialWarehouse_ListItem_OnClick(__instance, sv);
		}
		private static void Patch_MaterialWarehouse_ListItem_OnClick(Panel_MaterialWarehouse __instance, UIScrollView sv) {
			IEnumerator Consumable_Description_ResetScrollNextFrame(UILabel label, UIScrollView sv) {
				if (!label || !sv) yield break;

				yield return null;

				Consumable_Description_RefreshLayout(label, sv);
			}

			var _listCellData = __instance.XGetFieldValue<List<ItemCellMaterialData>>("_listCellData");
			if (_listCellData == null || _listCellData.Count == 0) {
				Plugin.Logger.LogWarning("cellListData null or empty");
				return;
			}

			var _reGrid = __instance.XGetFieldValue<UIReuseGrid>("_reGrid");
			if (!_reGrid) {
				Plugin.Logger.LogWarning("reGrid null");
				return;
			}

			foreach (var cell in _listCellData) {
				var ori = cell.callback;
				cell.callback = delegate (UIMaterialWarehouse s) {
					Plugin.Logger.LogWarning("Item clicked, Reposition ScrollView");
					ori(s);

					var desc = __instance.XGetFieldValue<UILabel>("_lblItemDesc");
					__instance.StartCoroutine(Consumable_Description_ResetScrollNextFrame(desc, sv));
				};
			}
			_reGrid.UpdateAllCellData();
		}
		#endregion

		#region ---- Invalidate UILabel after screen size changed
		private static void Patch_UILabel_Resolution_After_Screen_Resize(uint msg) {
			if (msg == 0x0005) {
				IEnumerator Fn() {
					yield return new WaitForSecondsRealtime(0.1f);

					var labels = GameObject.FindObjectsByType<UILabel>(FindObjectsSortMode.None);
					foreach (var label in labels)
						label.Invalidate(false);
				}

				GameObject.FindFirstObjectByType<MonoBehaviour>()?.StartCoroutine(Fn());
			}
		}
		#endregion
	}
}
