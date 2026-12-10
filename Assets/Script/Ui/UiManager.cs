using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UiManager : MonoBehaviour
{
    [SerializeField] private GameObject townPanel;
    public GameObject TownPanel { get { return townPanel; } set { townPanel = value; } }

    [SerializeField] private TerrainSlot centerSlot;

    [SerializeField] private TerrainSlot[] areaSlots;

    [SerializeField] private GameObject unitDragPrefab;

    [SerializeField] private GameObject outsideTownParent;

    [SerializeField] private GameObject yieldIconPrefab;
    public GameObject YieldIconPrefab { get { return yieldIconPrefab; } }

    [SerializeField] private List<GameObject> allUnitDrag;
    public List<GameObject> AllUnitDrag { get { return allUnitDrag; } set { allUnitDrag = value; } }

    [SerializeField] private TerrainSlot currentSlot;

    [SerializeField] private GameObject blockImage;

    [SerializeField] private GameObject professionPanel;

    [SerializeField] private TMP_Text labelQuestionText;

    [SerializeField] private TMP_Text[] btnYieldTexts;
    
    [SerializeField] private Transform foodParent;

    [SerializeField] private TMP_Text foodText;

    [SerializeField] private List<GameObject> foodIconList = new List<GameObject>();

    // Ship

    [SerializeField] private ShipInPort currentShipIcon; // current ship icon a player has selected

    [SerializeField] private StockSlot[] stockSlots;

    [SerializeField] private CargoSlot[] cargoSlots; // ship's cargo
    public CargoSlot[] CargoSlots { get { return cargoSlots; } }

    [SerializeField] private List<GameObject> allShipIcons;
    public List<GameObject> AllShipIcons { get { return allShipIcons; } set { allShipIcons = value; } }

    [SerializeField] private GameObject shipInPortPrefab;
    
    [SerializeField] private GameObject portShipsParent;

    [SerializeField] private GameObject stockDragPrefab; // icon dragged from town's stock
    public GameObject StockDragPrefab { get { return stockDragPrefab; } }

    [SerializeField] private GameObject cargoDragPrefab; // icon dragged from ship's cargo

    [SerializeField] private GameObject purchaseShipPanel;
    public GameObject PurchaseShipPanel { get { return purchaseShipPanel; } }

    [SerializeField]
    private LandUnit curLandUnit;
    public LandUnit CurLandUnit { get { return curLandUnit; } set { curLandUnit = value; } }

    [SerializeField]
    private GameObject orderPanel;
    public GameObject OrderPanel { get { return orderPanel; } set { orderPanel = value; } }

    [SerializeField]
    private GameObject trainUnitPanel;
    public GameObject TrainUnitPanel { get { return trainUnitPanel; } }

    [SerializeField] private GameObject europePortUnitParent;

    [SerializeField]
    private List<GameObject> waitingLandUnitsInEuropeIcons; //icons of people waiting at the port
    public List<GameObject> WaitingLandUnitsInEuropeIcons { get { return waitingLandUnitsInEuropeIcons; } }

    [SerializeField]
    private UnitDrag curUnitIcon; //current land Unit icon a player has selected
    public UnitDrag CurUnitIcon { get { return curUnitIcon; } set { curUnitIcon = value; } }

    // [Header("Unit Info UI")]
    // [SerializeField]
    // private UnitInfoPanel unitInfoPanel;
    // public UnitInfoPanel UnitInfoPanel { get { return unitInfoPanel; } }


    // Price
    [SerializeField] TMP_Text moneyText;
    [SerializeField] TMP_Text moneyEuropeText;

    // Name panel: date / turn and player faction + flag (Town and Europe panels)
    [SerializeField] TMP_Text dateText;
    [SerializeField] TMP_Text dateEuropeText;
    [SerializeField] TMP_Text factionText;
    [SerializeField] TMP_Text factionEuropeText;
    [SerializeField] Image flagImage;
    [SerializeField] Image flagEuropeImage;

    [Header("Production")]
    [SerializeField] private GameObject productionPanel; // production chain / terrain resource table (R key)
    public GameObject ProductionPanel { get { return productionPanel; } }

    [Header("Unit HUD")]
    [SerializeField] private GameObject unitHud; // bottom-left plank: selected unit + terrain
    [SerializeField] private Image hudUnitImage;
    [SerializeField] private Image hudFlagImage;
    [SerializeField] private TMP_Text hudNameText;
    [SerializeField] private TMP_Text hudStatText;
    [SerializeField] private TMP_Text hudExtraText;
    [SerializeField] private TMP_Text hudTerrainText;
    [SerializeField] private Image[] hudYieldIcons;
    [SerializeField] private TMP_Text[] hudYieldTexts;
    private Hex hoverHex;
    private Unit hoverUnit; // foreign unit under the mouse
    private int hudStateHash;

    [Header("Relations")]
    [SerializeField] private GameObject relationsPanel; // faction relations table (F key)
    public GameObject RelationsPanel { get { return relationsPanel; } }
    [SerializeField] private Image[] relFlag;
    [SerializeField] private Image[] relLeader;
    [SerializeField] private TMP_Text[] relName;
    [SerializeField] private TMP_Text[] relStatus;

    [Header("New Turn")]
    [SerializeField] private GameObject newTurnPanel; // wooden plank pop-up shown when the player's turn starts
    [SerializeField] private TMP_Text newTurnDateText;
    [SerializeField] private TMP_Text newTurnReportText;
    [SerializeField] private Image newTurnFlagImage;
    [SerializeField] private Image newTurnLeaderImage;
    private List<string> turnReport = new List<string>(); // news collected while the turn changes

    [Header("Europe")]
    [SerializeField] private GameObject europePanel;

    [SerializeField] private GameObject toEuropeShipsParent;

    [SerializeField] private GameObject fromEuropeShipsParent;

    [SerializeField] private List<GameObject> allShipToEuropeIcons;

    [SerializeField] private List<GameObject> allShipFromEuropeIcons;

    [SerializeField] private List<GameObject> allShipInEuropeIcons;
    public List<GameObject> AllShipInEuropeIcons { get { return allShipInEuropeIcons; } }

    [SerializeField] private GameObject europePortShipsParent; 
    
    [SerializeField] private CargoSlot[] cargoSlotsEurope; // ship's cargo hold (Europe)
    public CargoSlot[] CargoSLotEurope { get { return cargoSlotsEurope; } }

    [SerializeField] private StockSlot[] stockSlotsEurope; // Europe's port slot

    [SerializeField] private bool inEurope;
    public bool InEurope { get { return inEurope; } }

    
    [SerializeField] private GameObject shipDragPrefab; // ship icon drag
    public GameObject ShipDragPrefab { get { return shipDragPrefab; } }

    public static UiManager instance;

    void Awake()
    {
        instance = this;
    }

    public void SetUpHexSlots(Hex centerHex, Hex[] aroundHexes)
    {
        centerSlot.HexSlotInit(centerHex);
        // Setup auto Food production on ConterSlot

        if (centerSlot.Hex.YieldID == -1)
        centerSlot.SelectYield(0); // ← first open: set food + Accumulate + icons (once)
        else
        centerSlot.AdjustActualYield(); // ← later opens: only show icons, NO Accumulate

        for (int i = 0; i < areaSlots.Length; i++)
        {
            areaSlots[i].HexSlotInit(aroundHexes[i]);
        }
    }

    public void SetupCurrentTown(Hex curHex, Hex[] aroundHexes) 
    {
        DestoryOldUnitDrag();
        SetUpHexSlots(curHex, aroundHexes);
        CheckShipArriveWithPassenger(curHex); // passengers get off the ship at the town
        SetupUnitDragOutSideTown(curHex);
        SetUpUnitDragWorkingInTerrain();
        SetupYieldInTerrain();
        UpdateTotalFoodIcons();
        SetupStockslots(curHex);
        SetupShipsInPort(curHex);
        SetupShipsCargoSlot(curHex);
        UpdateMoneyText();
    }

    public void SetupParentSpacing(int n, Transform parent, int iconWidth, int parentWidth)
    {
        if (n <= 1) return;

        HorizontalLayoutGroup layout = parent.GetComponent<HorizontalLayoutGroup>();

        int totalWidth = iconWidth * n;
        int excessWidth = totalWidth - parentWidth;

        if (excessWidth <= 0) return;

        int result = excessWidth / (n - 1);
        layout.spacing = -result;
    }

    public void DestoryOldUnitDrag()
    {
        if (inEurope)
        {
            foreach (GameObject obj in waitingLandUnitsInEuropeIcons)
            {
                Destroy(obj);
            }
            waitingLandUnitsInEuropeIcons.Clear();
        }
        else
        {
            foreach (GameObject obj in allUnitDrag)
            {
                Destroy(obj);
            }
            allUnitDrag.Clear();
        }
    }

    private void HideUnitWorkInTown(Hex hex)
    {
        foreach (Unit unit in hex.UnitsInHex)
        {
            if (unit.UnitStatus == UnitStatus.WorkInField)
                unit.gameObject.SetActive(false);
        }
    }

    private void SetupUnitDragOutSideTown(Hex hex)
    {
        foreach (Unit unit in hex.UnitsInHex)
        {
            if (unit.UnitType == UnitType.Land && unit.UnitStatus == UnitStatus.None)
            {
                GameObject unitObj = Instantiate(unitDragPrefab, outsideTownParent.transform);
                allUnitDrag.Add(unitObj);

                UnitDrag unitDrag = unitObj.GetComponent<UnitDrag>();
                unitDrag.UnitInit((LandUnit)unit);
            }
        }
    }

    public void SetUpUnitDragWorkingInTerrain()
    {
        foreach (TerrainSlot terrainSlot in areaSlots)
        {
            if (terrainSlot.Hex == null) continue;

            if (terrainSlot.Hex.Labor != null)
            {
                GameObject unitObj = Instantiate(unitDragPrefab, terrainSlot.LaborParnet);
                allUnitDrag.Add(unitObj);

                UnitDrag unitDrag = unitObj.GetComponent<UnitDrag>();
                unitDrag.UnitInit((LandUnit)terrainSlot.Hex.Labor);

                unitDrag.IconParent = terrainSlot.LaborParnet;
                unitDrag.WorkAtNewTerrainSlot(terrainSlot);
            }
        }
    }

    private void SetupYieldInTerrain()
    {
        foreach (TerrainSlot terrainSlot in areaSlots)
        {
            if (terrainSlot.Hex == null) continue;

            if (terrainSlot.Hex.Labor != null && terrainSlot.Hex.YieldID != -1)
            terrainSlot.AdjustActualYield();
        }
    }

    public void RemoveAllYieldIcons()
    {
        centerSlot.RemoveYieldIcons();

        foreach (TerrainSlot terrainSlot in areaSlots)
        {
            if (terrainSlot.Hex == null) continue;

            terrainSlot.RemoveYieldIcons();
        }
    }

    public void ToggleTownPanel(bool show)
    {
        if (show == false)
        {
            DestoryOldUnitDrag();
            RemoveAllYieldIcons();
            HideUnitWorkInTown(GameManager.instance.CurTown.CurHex);
            DestroyAllShipIcons();
            DisableAllCargoSlots(cargoSlots);
            DeleteAllCargoDragsInSlots(cargoSlots);
        }
        else
        {
            ToggleProductionPanel(false);
            ToggleRelationsPanel(false);
        }

        townPanel.SetActive(show);
    }

    public void ToggleEuropePanel(bool flag)
    {
        if (flag == false)
        {
            DestroyAllShipsEuropeIcons();
            DisableAllCargoSlots(cargoSlotsEurope);
            DeleteAllCargoDragsInSlots(cargoSlotsEurope);

            europePanel.SetActive(false);
            inEurope = false;
        } else
        {
            ToggleProductionPanel(false);
            ToggleRelationsPanel(false);
            townPanel.SetActive(false);
            europePanel.SetActive(true);
            inEurope = true;

            SetupShipsToEurope(EuropeManager.instance.ShipsToEurope);
            SetupShipsFromEurope(EuropeManager.instance.ShipsFromEurope);
            SetupShipsInEurope(EuropeManager.instance.ShipsInEurope);
            SetupShipsCargoSlotEurope(EuropeManager.instance.ShipsInEurope);
            DestoryOldUnitDrag();
            SetUpUnitDragInEuropePort();
            SetupStockSlotEurope();
            UpdateMoneyEuropeText();
        }
    }

    public void RefreshEuropePanel()
    {
        if (!inEurope) return;   // panel closed → nothing to update

        DestroyAllShipsEuropeIcons();
        DisableAllCargoSlots(cargoSlotsEurope);
        DeleteAllCargoDragsInSlots(cargoSlotsEurope);

        SetupShipsToEurope(EuropeManager.instance.ShipsToEurope);
        SetupShipsFromEurope(EuropeManager.instance.ShipsFromEurope);
        SetupShipsInEurope(EuropeManager.instance.ShipsInEurope);
        SetupShipsCargoSlotEurope(EuropeManager.instance.ShipsInEurope);
    }

    public void UpdateLabelQuestionText()
    {
        if (currentSlot == null) return;

        string s = string.Format("Select a profession for {0}", currentSlot.Hex.Labor.UnitName);
        labelQuestionText.text = s;
    }

    public void UpdateButtonTextsYield()
    {
        if (currentSlot == null) return;

        for (int i = 0; i < btnYieldTexts.Length; i++)
        {
            int id = GameManager.instance.GetIfProductIDDoubledFromExpert(currentSlot.Hex);
            int n = 0;

            if (i == id)
                n = currentSlot.NormalYield[i] * 2;
            else
                n = currentSlot.NormalYield[i];

            string s = string.Format("{0} {1}", 
            n,
            GameManager.instance.ProductDatas[i].productName);

            btnYieldTexts[i].text = s;
        }
    }

    public void SelectProfession(TerrainSlot slot)
    {
        currentSlot = slot;

        UpdateLabelQuestionText();
        UpdateButtonTextsYield();

        blockImage.SetActive(true);
        professionPanel.SetActive(true);
    }

    public void SelectYield(int i) // Link to Select Profession Button on UI
    {
        Debug.Log($"Select: {i}");

        if (currentSlot != null)
            currentSlot.SelectYield(i);

        blockImage.SetActive(false);
        professionPanel.SetActive(false);

        if (currentSlot.Hex.YieldID == 0)
            UpdateTotalFoodIcons();
    }

    public void UpdateTotalFoodIcons()
    {
        foreach (GameObject obj in foodIconList) Destroy(obj);

        foodIconList.Clear();

        foodText.text = GameManager.instance.CurTown.TotalYieldThisTurn[0].ToString();
        foodText.gameObject.SetActive(true);
        
        for (int i = 0; i < GameManager.instance.CurTown.TotalYieldThisTurn[0]; i++)
        {
            GameObject iconobj = GenerateFoodIcon();
            foodIconList.Add(iconobj);
        }

        SetupParentSpacing(GameManager.instance.CurTown.TotalYieldThisTurn[0], foodParent, 64, 300);
    }

    public GameObject GenerateFoodIcon()
    {
        GameObject foodObj = Instantiate(yieldIconPrefab, foodParent);
        Image iconImg = foodObj.GetComponent<Image>();

        iconImg.sprite = GameManager.instance.ProductDatas[0].icons[0];

        return foodObj;
    }

    public void CheckActiveUIPanel()
    {
        if (townPanel.activeInHierarchy) ToggleTownPanel(false);

        if (europePanel.activeInHierarchy) ToggleEuropePanel(false);

        ToggleProductionPanel(false);
        ToggleNewTurnPanel(false);
        ToggleRelationsPanel(false);
    }

    // Relations panel (F key): every faction, how they feel about us and who they fight

    public void ToggleRelationsPanel(bool flag)
    {
        if (relationsPanel == null) return;

        if (flag) RefreshRelationsPanel();
        relationsPanel.SetActive(flag);
    }

    public void CheckRelationsPanel()
    {
        if (relationsPanel == null) return;

        if (relationsPanel.activeInHierarchy)
        {
            ToggleRelationsPanel(false);
            return;
        }

        if (townPanel.activeInHierarchy) ToggleTownPanel(false);
        if (europePanel.activeInHierarchy) ToggleEuropePanel(false);
        ToggleProductionPanel(false);

        ToggleRelationsPanel(true);
    }

    private void RefreshRelationsPanel()
    {
        GameManager gameMgr = GameManager.instance;
        Faction player = gameMgr.PlayerFaction;

        // Europeans first, then natives
        List<Faction> others = new List<Faction>();
        foreach (Faction f in gameMgr.Factions) if (f != player && f.IsEuropean) others.Add(f);
        foreach (Faction f in gameMgr.Factions) if (f != player && !f.IsEuropean) others.Add(f);

        for (int k = 0; k < relName.Length; k++)
        {
            GameObject row = relName[k].transform.parent.gameObject;
            bool used = k < others.Count;
            row.SetActive(used);
            if (!used) continue;

            Faction f = others[k];
            bool met = f.MetByPlayer;
            bool gone = f.Units.Count == 0 && f.Towns.Count == 0;

            relFlag[k].sprite = f.FlagIcon;
            relFlag[k].color = met ? Color.white : new Color(0.4f, 0.4f, 0.4f, 1f);

            relLeader[k].sprite = f.LeaderSprite;
            relLeader[k].color = met ? Color.white : new Color(0f, 0f, 0f, 0.85f); // silhouette until we meet them

            relName[k].text = AiManager.NationName(f.Nation) + (f.IsEuropean ? "" : " <size=70%><color=#C8B89A>(native)</color></size>");

            if (gone)
                relStatus[k].text = "<color=#C8B89A>Eliminated</color>";
            else if (!met)
                relStatus[k].text = "<color=#C8B89A>Not yet met</color>";
            else if (f.AtPeaceWithPlayer)
                relStatus[k].text = "<color=#7CFC7C>At peace</color>";
            else
                relStatus[k].text = "<color=#FF6A5A>At war</color>";
        }
    }

    // Unit HUD: selected unit stats + terrain under it (or under the mouse)

    void LateUpdate()
    {
        RefreshUnitHud();
    }

    public void SetHoverHex(Hex hex)
    {
        hoverHex = hex;
    }

    public void ClearHoverHex(Hex hex)
    {
        if (hoverHex == hex) hoverHex = null;
    }

    public void SetHoverUnit(Unit unit)
    {
        hoverUnit = unit;
    }

    public void ClearHoverUnit(Unit unit)
    {
        if (hoverUnit == unit) hoverUnit = null;
    }

    private void RefreshUnitHud()
    {
        if (unitHud == null || GameManager.instance == null) return;

        GameManager gameMgr = GameManager.instance;
        Unit selected = gameMgr.CurUnit;

        if (selected != null && (selected.Faction != gameMgr.PlayerFaction || !selected.gameObject.activeInHierarchy))
            selected = null;

        // A foreign unit under the mouse takes over the HUD while it is visible to us
        Unit foreign = hoverUnit;
        if (foreign != null && (foreign.Faction == gameMgr.PlayerFaction || !foreign.IsSeenByPlayer()))
            foreign = null;

        // The hex under a unit usually gets the mouse first, so also look for a foreign unit on the hovered hex
        if (foreign == null && hoverHex != null)
        {
            foreach (Unit u in hoverHex.UnitsInHex)
            {
                if (u != null && u.Faction != gameMgr.PlayerFaction && u.IsSeenByPlayer())
                {
                    foreign = u;
                    break;
                }
            }
        }

        Unit unit = foreign != null ? foreign : selected;
        bool show = unit != null;

        if (unitHud.activeSelf != show) unitHud.SetActive(show);
        if (!show) return;

        Hex hex = foreign != null ? foreign.CurHex : (hoverHex != null ? hoverHex : unit.CurHex);

        // Only rebuild the texts when something changed
        int state = System.HashCode.Combine(unit.GetInstanceID(), unit.MovePoint, unit.UnitStatus, unit.Strength,
            hex != null ? hex.GetInstanceID() : 0, hex != null && hex.IsExplored, hex != null && hex.HasForest, hex != null && hex.HasTown);
        state = System.HashCode.Combine(state, unit.Faction.AtPeaceWithPlayer, unit.Faction.MetByPlayer);
        if (state == hudStateHash) return;
        hudStateHash = state;

        // Unit
        hudUnitImage.sprite = unit.UnitSprite.sprite;
        hudFlagImage.sprite = unit.Faction.FlagIcon;

        if (foreign != null)
        {
            // Foreign unit: only what we could see from outside
            hudNameText.text = $"{unit.UnitName} <size=70%><color=#C8B89A>(Foreign)</color></size>";
            hudStatText.text = $"Strength <color=yellow>{unit.Strength}</color>    Vision <color=yellow>{unit.VisualRange}</color>";

            string relation;
            if (!unit.Faction.MetByPlayer) relation = "<color=#C8B89A>Not yet met</color>";
            else if (unit.Faction.AtPeaceWithPlayer) relation = "<color=#7CFC7C>At peace</color>";
            else relation = "<color=#FF6A5A>At war</color>";
            hudExtraText.text = $"{GetNationName(unit.Faction.Nation)}  ·  {relation}";

            RefreshHudTerrain(hex);
            return;
        }

        hudNameText.text = unit.UnitName;
        hudStatText.text = $"Strength <color=yellow>{unit.Strength}</color>    " +
            $"Moves <color=yellow>{unit.MovePoint}/{unit.MovePointMax}</color>    " +
            $"Vision <color=yellow>{unit.VisualRange}</color>";

        string extra = "Status: " + GetUnitStatusText(unit.UnitStatus);
        if (unit.UnitType == UnitType.Land)
        {
            LandUnit land = (LandUnit)unit;
            extra += $"\nTools {land.ToolsNum}  ·  Muskets {land.MusketsNum}  ·  Horses {land.HorseNum}";
        }
        else
        {
            NavalUnit ship = (NavalUnit)unit;
            int cargoUsed = ship.CargoList.FindAll(c => c.Quantity > 0).Count;
            extra += $"\nHolds {cargoUsed + ship.Passengers.Count}/{ship.CargoHoldNum}  ·  Passengers {ship.Passengers.Count}";
        }
        hudExtraText.text = extra;

        // Terrain
        RefreshHudTerrain(hex);
    }

    private void RefreshHudTerrain(Hex hex)
    {
        int shown = 0;

        if (hex == null)
        {
            hudTerrainText.text = "";
        }
        else if (!hex.IsExplored)
        {
            hudTerrainText.text = "Unexplored land";
        }
        else
        {
            string name = string.IsNullOrEmpty(hex.HexName) ? hex.HexType.ToString() : hex.HexName;
            string tags = "";
            if (hex.HasForest) tags += "  ·  Forest";
            if (hex.HasRiver) tags += "  ·  River";
            if (hex.HasTown) tags += "  ·  Settlement";
            hudTerrainText.text = $"<color=yellow>{name}</color>{tags}     Move cost {hex.MoveCost}";

            // Resources this tile gives (icon + amount)
            int[] yields = hex.ResourceYields;
            for (int i = 0; yields != null && i < yields.Length && shown < hudYieldIcons.Length; i++)
            {
                if (yields[i] <= 0) continue;
                hudYieldIcons[shown].sprite = GameManager.instance.ProductDatas[i].icons[0];
                hudYieldTexts[shown].text = yields[i].ToString();
                hudYieldIcons[shown].gameObject.SetActive(true);
                shown++;
            }
        }

        for (int i = shown; i < hudYieldIcons.Length; i++)
            hudYieldIcons[i].gameObject.SetActive(false);
    }

    private string GetUnitStatusText(UnitStatus status)
    {
        switch (status)
        {
            case UnitStatus.Fortified: return "Fortified";
            case UnitStatus.Clearing: return "Clearing forest";
            case UnitStatus.Building: return "Building settlement";
            case UnitStatus.OnBoard: return "On board a ship";
            case UnitStatus.ToBoard: return "Waiting to board";
            case UnitStatus.WorkInField: return "Working in the field";
            case UnitStatus.WorkInTown: return "Working in town";
            case UnitStatus.Hidden: return "In Europe";
            default: return "Ready";
        }
    }

    // HUD buttons

    public void HudEndTurn()
    {
        if (!GameManager.instance.PlayerTurn) return; // AI is still moving
        GameManager.instance.EndTurn();
    }

    // New turn pop-up: date, turn and the news of this turn

    public void ClearTurnReport()
    {
        turnReport.Clear();
    }

    public void AddTurnReport(string line)
    {
        turnReport.Add(line);
    }

    public void ShowNewTurnPanel()
    {
        if (newTurnPanel == null) return;

        GameManager gameMgr = GameManager.instance;
        Faction player = gameMgr.PlayerFaction;

        if (newTurnDateText != null)
            newTurnDateText.text = $"{gameMgr.GetDateText()}  -  Turn {gameMgr.GameTurn + 1}";

        if (newTurnFlagImage != null)
            newTurnFlagImage.sprite = player.FlagIcon;

        if (newTurnLeaderImage != null && player.LeaderSprite != null)
            newTurnLeaderImage.sprite = player.LeaderSprite;

        if (newTurnReportText != null)
        {
            const int MAX_LINES = 8; // keep the board readable when many prices change

            if (turnReport.Count == 0)
                newTurnReportText.text = "A quiet season. No news from Europe, Governor.";
            else if (turnReport.Count <= MAX_LINES)
                newTurnReportText.text = "- " + string.Join("\n- ", turnReport);
            else
                newTurnReportText.text = "- " + string.Join("\n- ", turnReport.GetRange(0, MAX_LINES - 1))
                    + $"\n- ...and {turnReport.Count - (MAX_LINES - 1)} more news.";
        }

        newTurnPanel.SetActive(true);
    }

    public void ToggleNewTurnPanel(bool flag)
    {
        if (newTurnPanel == null) return;

        newTurnPanel.SetActive(flag);
    }

    public bool IsNewTurnPanelOpen()
    {
        return newTurnPanel != null && newTurnPanel.activeInHierarchy;
    }

    // Production panel (R key): shows the production chains / which terrain gives which resource

    public void ToggleProductionPanel(bool flag)
    {
        if (productionPanel == null) return;

        productionPanel.SetActive(flag);
    }

    public void CheckProductionPanel()
    {
        if (productionPanel == null) return;

        if (productionPanel.activeInHierarchy)
        {
            ToggleProductionPanel(false);
        }
        else
        {
            // Only one big panel at a time: close Town / Europe first
            if (townPanel.activeInHierarchy) ToggleTownPanel(false);
            if (europePanel.activeInHierarchy) ToggleEuropePanel(false);
            ToggleRelationsPanel(false);

            ToggleProductionPanel(true);
        }
    }

    public void SetupStockslots(Hex hex)
    {
        for (int i = 0; i < stockSlots.Length; i++)
        {
            stockSlots[i].StockInit(i, hex.Town, inEurope);
            //stockSlots[i].StockInit(i, hex.Town, GameManager.instance.ProductDatas[i].icons[0]);
        }
    }

    public void SetupShipsInPort(Hex hex)
    {
        foreach (Unit unit in hex.UnitsInHex)
        {
            if (unit.UnitType == UnitType.Naval)
            {
                GameObject unitObj = Instantiate(shipInPortPrefab, portShipsParent.transform);
                allShipIcons.Add(unitObj);

                ShipInPort shipIcon = unitObj.GetComponent<ShipInPort>();
                shipIcon.UnitInit((NavalUnit)unit, false);
            }
        }
    }

    public void SetupCargoSlot(NavalUnit ship, CargoSlot[] targetSlot)
    {
        for (int i = 0; i < targetSlot.Length; i++)
        {
            if (i < ship.CargoHoldNum)
            {
                targetSlot[i].gameObject.SetActive(true);
                targetSlot[i].SlotInit(ship, i);
            }
            else targetSlot[i].gameObject.SetActive(false);
        }
        UpdateCargoSlots(ship, targetSlot);
    }

    private void SetupShipsCargoSlot(Hex hex)
    {
        foreach (Unit unit in hex.UnitsInHex)
        {
            if (unit.UnitType == UnitType.Naval)
            {
                // first ship
                NavalUnit firstShip = unit.gameObject.GetComponent<NavalUnit>();
                SetupCargoSlot(firstShip, cargoSlots);

                break;
            }
        }
    }

    private void DestroyAllShipIcons()
    {
        foreach (GameObject obj in allShipIcons)
        {
            Destroy(obj);
        }
        allShipIcons.Clear();
    }

    private void DisableAllCargoSlots(CargoSlot[] cargoSlots)
    {
        foreach (CargoSlot slot in cargoSlots)
        {
            slot.gameObject.SetActive(false);
        }
    }

    private void DeleteAllCargoDragsInSlots(CargoSlot[] cargoSlots)
    {
        foreach (CargoSlot slot in cargoSlots)
        {
            if (slot.CargoDrag != null)
            {
                Destroy(slot.CargoDrag.gameObject);
                slot.CargoDrag = null;
            }
        }
    }

    public void UpdateCargoSlots(NavalUnit ship, CargoSlot[] cargoSlots) // Update icon in ship's hold
    {
        DeleteAllCargoDragsInSlots(cargoSlots);

        for (int i = 0; i < ship.CargoList.Count; i++)
        {
            GameObject cargoDragObj = Instantiate(cargoDragPrefab, 
            cargoSlots[i].transform.position,
            Quaternion.identity, cargoSlots[i].transform);

            CargoDrag cargoDrag = cargoDragObj.GetComponent<CargoDrag>();
            cargoSlots[i].CargoDrag = cargoDrag;

            int productId = ship.CargoList[i].ProductID;
            Sprite icon = GameManager.instance.ProductDatas[productId].icons[0];

            cargoDrag.CargoDragInit(ship, icon, i);
        }
    }

    public void ToggleStockDragRayCast(bool flag)
    {
        foreach (StockSlot slot in stockSlots)
        {
            slot.ToggleRayCastStockDrag(flag);
        }
    }

    public void CheckEuropePanel()
    {
        if (europePanel.activeInHierarchy)
            ToggleEuropePanel(false);
        else 
            ToggleEuropePanel(true);
    }

    private void SetupShipsToEurope(List<ShipInTransit> shipToEU)
    {
        foreach (ShipInTransit shipInTransit in shipToEU)
        {
            GameObject unitObj = Instantiate(shipInPortPrefab,toEuropeShipsParent.transform);
            allShipToEuropeIcons.Add(unitObj);

            ShipInPort shipIcon = unitObj.GetComponent<ShipInPort>();
            shipIcon.UnitInit(shipInTransit.Ship, false);
            shipIcon.UpdateTurnText(shipInTransit.TurnLeft);
        }
    }

    public void DestroyShipIcons(List<GameObject> shipList)
    {
        foreach (GameObject obj in shipList)
        {
            Destroy(obj);
        } shipList.Clear();
    }

    private void DestroyAllShipsEuropeIcons()
    {
        DestroyShipIcons(allShipToEuropeIcons);
        DestroyShipIcons(allShipFromEuropeIcons);
        DestroyShipIcons(allShipInEuropeIcons);
    }

    public void SetupShipsInEurope(List<NavalUnit> ships)
    {
        foreach (Unit unit in ships)
        {
            if (unit.UnitType == UnitType.Naval)
            {
                GameObject unitObj = Instantiate(shipInPortPrefab, europePortShipsParent.transform);
                allShipInEuropeIcons.Add(unitObj);

                ShipInPort shipIcon = unitObj.GetComponent<ShipInPort>();
                shipIcon.UnitInit((NavalUnit)unit, true);
            }
        }
    }

    private void SetupShipsCargoSlotEurope(List<NavalUnit> ships)
    {
        foreach (Unit unit in ships)
        {
            if (unit.UnitType == UnitType.Naval)
            {
                // first ship
                NavalUnit firstShip = 
                unit.gameObject.GetComponent<NavalUnit>();
                SetupCargoSlot(firstShip, cargoSlotsEurope);

                break;
            }
        }
    }

    private void SetupShipsFromEurope(List<ShipInTransit> shipToEU)
    {
        foreach (ShipInTransit shipInTransit in shipToEU)
        {
            GameObject unitObj = Instantiate(shipInPortPrefab,
            fromEuropeShipsParent.transform);
            allShipFromEuropeIcons.Add(unitObj);

            ShipInPort shipIcon = unitObj.GetComponent<ShipInPort>();
            shipIcon.UnitInit(shipInTransit.Ship, false);
            shipIcon.UpdateTurnText(shipInTransit.TurnLeft);
        }
    }

    public void UpdateIconsFromEuropeToNewWorld()
    {
        DestroyShipIcons(allShipFromEuropeIcons);
        SetupShipsFromEurope(EuropeManager.instance.ShipsFromEurope);

        DestroyShipIcons(allShipInEuropeIcons);
        SetupShipsInEurope(EuropeManager.instance.ShipsInEurope);
        
        DeleteAllCargoDragsInSlots(cargoSlotsEurope);
        DisableAllCargoSlots(cargoSlotsEurope);
        SetupShipsCargoSlotEurope(EuropeManager.instance.ShipsInEurope);
    }

    public void SetupStockSlotEurope()
    {
        for (int i = 0; i < stockSlotsEurope.Length; i++)
        {
            stockSlotsEurope[i].StockInitEurope(i);
        }
    }

    // Setup selected ship's cargo slot in New World
    public void SetupSelectedShipsCargoSlot(NavalUnit ship)
    {
        SetupCargoSlot(ship, cargoSlots);
        UpdateCargoSlots(ship, cargoSlots);
    }

    // Setup selected ship's cargo slot inEurope
    public void SetupSelectedShipsCargoSlotEurope(NavalUnit ship)
    {
        SetupCargoSlot(ship, cargoSlotsEurope);
        UpdateCargoSlots(ship, cargoSlotsEurope);
    }

    // Money Medthod

    public void UpdateMoneyText()
    {
        moneyText.text = $"{GameManager.instance.PlayerFaction.Money}";
        UpdateNamePanel(dateText, factionText, flagImage);
    }

    public void UpdateMoneyEuropeText()
    {
        moneyEuropeText.text = $"{GameManager.instance.PlayerFaction.Money}";
        UpdateNamePanel(dateEuropeText, factionEuropeText, flagEuropeImage);
    }

    // Date / turn and faction + flag shown next to the money

    private void UpdateNamePanel(TMP_Text date, TMP_Text faction, Image flag)
    {
        GameManager gameMgr = GameManager.instance;

        if (date != null)
            date.text = $"{gameMgr.GetDateText()}  -  Turn {gameMgr.GameTurn + 1}";

        if (faction != null)
            faction.text = GetNationName(gameMgr.PlayerFaction.Nation);

        if (flag != null)
            flag.sprite = gameMgr.PlayerFaction.FlagIcon;
    }

    private string GetNationName(Nation nation)
    {
        if (nation == Nation.Netherland) return "Netherlands";
        return nation.ToString();
    }

    // Colony Medthod

    public void ShowColonyClearLandText()
    {
        DialogManager.instance.ShowColonyClearLandText();
    }

    public void ShowColonyNotEnoughToolsText(int n)
    {
        DialogManager.instance.ShowColonyNotEnoughToolsText(n);
    }

    public void ShowColonyHasOtherTownAroundText()
    {
        DialogManager.instance.ShowColonyHasOtherTownAround();
    }

    public void ShowColonyNoForestText()
    {
        DialogManager.instance.ShowColonyNoForestText();
    }

    // Purchase / training medthod

    public void AddNewShipInEurope(int i)
    {
        if (!GameManager.instance.CheckShipPriceAndMoney(i))
            return;

        NavalUnit ship = GameManager.instance.GenerateHiddenShip(i);
        EuropeManager.instance.ShipsInEurope.Add(ship);

        //Hide ship game object in map01
        ship.gameObject.SetActive(false);

        GameObject unitObj = Instantiate(shipInPortPrefab, europePortShipsParent.transform);
        allShipInEuropeIcons.Add(unitObj);

        ShipInPort shipIcon = unitObj.GetComponent<ShipInPort>();
        shipIcon.UnitInit(ship, true);

        GameManager.instance.PayShipPrice(i);
        UpdateMoneyEuropeText();
        TogglePurchasePanel(false);

        SetupSelectedShipsCargoSlotEurope(ship);
    }

    public void CheckShipArriveWithPassenger(Hex hex)
    {
        foreach (Unit unit in hex.UnitsInHex)
        {
            if (unit.UnitType == UnitType.Naval)
            {
                NavalUnit ship = (NavalUnit)unit;
                GameManager.instance.CheckPassengerArriving(ship, hex, ship.Faction);
            }
        }
    }

    private void SwapUnitMemberInTownToTheFront(List<Unit> unitList)
    {
        if (CurLandUnit == null) return;

        int i = unitList.IndexOf(curLandUnit);

        if (i == -1) return;

        Unit unit = unitList[i];

        unitList.RemoveAt(i);
        unitList.Insert(0, unit);  
    }

    private void SwapUnitMemberInEuropeToTheFront(List<LandUnit> landUnitList)
    {
        if (CurLandUnit == null) return;

        int i = landUnitList.IndexOf(curLandUnit);

        if (i == -1) return;

        LandUnit landUnit = landUnitList[i];

        landUnitList.RemoveAt(i);
        landUnitList.Insert(0, landUnit);
    }

    private void MoveToTheFront()
    {
        if (inEurope) SwapUnitMemberInEuropeToTheFront(EuropeManager.instance.LandUnitsInEurope);
        else SwapUnitMemberInTownToTheFront(GameManager.instance.CurTown.CurHex.UnitsInHex);
    }

    public void SetOrderForLandUnit(int i)
    {
        if (curLandUnit == null) return;

        switch (i)
        {
            case 0:
                curLandUnit.UnitStatus = UnitStatus.None;
                curUnitIcon.CheckStatusIcon();
                break;
            case 1:
                curLandUnit.UnitStatus = UnitStatus.ToBoard;
                curUnitIcon.CheckStatusIcon();
                break;
            case 2:
                MoveToTheFront();
                DestoryOldUnitDrag();

                if (inEurope) SetUpUnitDragInEuropePort();
                else
                {
                    SetupUnitDragOutSideTown(GameManager.instance.CurTown.CurHex);
                    SetUpUnitDragWorkingInTerrain();
                }
                break;
        }
        ToggleOrderPanel(false);
    }

    public void CreateUnitDragInEuropePort(int i) // Map with train each unit button 
    {
        if (!GameManager.instance.CheckLandUnitPriceAndMoney(i)) return;

        LandUnit landUnit = GameManager.instance.GenerateHiddenLandUnit(i);
        EuropeManager.instance.LandUnitsInEurope.Add(landUnit);

        // Hide unit's game object in map01
        landUnit.gameObject.SetActive(false);

        GameObject unitObj = Instantiate(unitDragPrefab, europePortUnitParent.transform);
        waitingLandUnitsInEuropeIcons.Add(unitObj);

        UnitDrag unitDrag = unitObj.GetComponent<UnitDrag>();
        unitDrag.UnitInit(landUnit);

        GameManager.instance.PayUnitPrice(i);
        UpdateMoneyEuropeText();
        // ToggleTrainPanel(false);
    }

    public void SetUpUnitDragInEuropePort()
    {
        foreach (LandUnit unit in EuropeManager.instance.LandUnitsInEurope)
        {
            if (unit.UnitType == UnitType.Land)
            {
                if (unit.UnitStatus == UnitStatus.None 
                || unit.UnitStatus == UnitStatus.ToBoard
                || unit.UnitStatus == UnitStatus.Hidden)
                {
                    GameObject unitObj = Instantiate(unitDragPrefab, europePortUnitParent.transform);
                    waitingLandUnitsInEuropeIcons.Add(unitObj);

                    UnitDrag unitDrag = unitObj.GetComponent<UnitDrag>();
                    unitDrag.UnitInit(unit);
                    unitDrag.CheckStatusIcon();
                }
            }
        }
    }

    public void CreateRandomImmigrantsUnitDragInEuropePort(int i) // Create random immigrants to new world
    {
        LandUnit landUnit = GameManager.instance.GenerateHiddenLandUnit(i);
        EuropeManager.instance.LandUnitsInEurope.Add(landUnit);

        // Hide unit's game object in map01
        landUnit.gameObject.SetActive(false);

        GameObject unitObj = Instantiate(unitDragPrefab, europePortUnitParent.transform);
        waitingLandUnitsInEuropeIcons.Add(unitObj);

        UnitDrag unitDrag = unitObj.GetComponent<UnitDrag>();
        unitDrag.UnitInit(landUnit);
    }

    public void TogglePurchasePanel(bool flag)
    {
        purchaseShipPanel.SetActive(flag);
    }

    public void ToggleTrainPanel(bool flag)
    {
        trainUnitPanel.SetActive(flag);
    }

    public void ToggleOrderPanel(bool flag)
    {
        blockImage.SetActive(flag);
        orderPanel.SetActive(flag);
    }
}