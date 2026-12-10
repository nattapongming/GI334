using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;

public class GameManager : MonoBehaviour
{
    // Grid

    [SerializeField] private Grid grid;
    [SerializeField] Transform hexParent;
    [SerializeField] GameObject hexPrefab;

    public const int WIDTH = 50;
    public const int HEIGHT = 60;

    [SerializeField] private Hex[,] allHexes = new Hex[WIDTH, HEIGHT];
    public Hex[,] AllHexes { get { return allHexes; } }

    [SerializeField] private HexData[] hexData;
    public HexData[] HexData { get { return hexData; } }

    [SerializeField] private bool showingText;
    [SerializeField] private int oceanEdgeIndex;

    // Event

    private bool foundNewLand = false; // has plater found a new world?
    public bool FoundNewLand { get { return foundNewLand; } set { foundNewLand = value; } }

    private bool firstTimeMakeLandfall = false;
    public bool FirstTimeMakeLandfall { get { return firstTimeMakeLandfall; } set { firstTimeMakeLandfall = value; } }

    private bool firstColonyBuilt = false; // has player built the first colony?
    public bool FirstColonyBuilt { get { return firstColonyBuilt; } set { firstColonyBuilt = value; } }
    private bool showFirstColonyPending = false; // show first colony panel at the start of the next player turn

    private bool firstGoodsToEurope = false; // has player shipped goods back to Europe?
    public bool FirstGoodsToEurope { get { return firstGoodsToEurope; } set { firstGoodsToEurope = value; } }

    // Biome placement


    public const int ARCTICNORTH = HEIGHT - 2; // 58
    public const int ARCTICSOUTH = 2;

    public const int TUNDRANORTH = HEIGHT - 6; // 54
    public const int TUNDRASOUTH = 6;

    public const int GRASSNORTH = HEIGHT - 12; // 48
    public const int GRASSSOUTH = 12;

    public const int PRAIRIENORTH = HEIGHT - 20; // 40
    public const int PRAIRIESOUTH = 20;

    public const int SAVANNANORTH = HEIGHT - 24; // 36
    public const int SAVANNASOUTH = 24;

    public const int TROPICALNORTH = HEIGHT - 30; // 30
    public const int TROPICALSOUTH = 30;

    public static GameManager instance;

    // Faction

    [SerializeField] private Faction playerFaction;
    public Faction PlayerFaction { get { return playerFaction; } }

    [SerializeField] private Faction[] factions;
    public Faction[] Factions { get { return factions; } }

    [SerializeField] private FactionData[] factionData;
    public FactionData[] FactionDatas { get { return factionData; } }

    [SerializeField] private Faction curForeignFaction; // cur Faction that player meet
    public Faction CurForeignFaction { get { return curForeignFaction; } set { curForeignFaction = value; } }


    // Unit Prefab

    [SerializeField] private GameObject landUnitPrefab;
    [SerializeField] private GameObject navelUnitPrefab;
    [SerializeField] private GameObject townPrefab;


    // Cur unit

    [SerializeField] private Unit curUnit;
    public Unit CurUnit { get { return curUnit; } set { curUnit = value; } }

    [SerializeField] private Unit curAiUnit;
    public Unit CurAiUnit { get { return curAiUnit; } set { curAiUnit = value; } }

    [SerializeField] private Unit curTarget; // enemy unit the player wants to attack
    public Unit CurTarget { get { return curTarget; } set { curTarget = value; } }

    [SerializeField] private Town curTown;
    public Town CurTown { get { return curTown; } set { curTown = value; } }

    // Unit Data

    [SerializeField] private LandUnitData[] landUnitData;
    public LandUnitData[] LandUnitData { get { return landUnitData; } }

    [SerializeField] private NavalUnitData[] navalUnitData;
    public NavalUnitData[] NavalUnitData { get { return navalUnitData; } }

    // Turn

    [SerializeField] private int gameTurn;
    public int GameTurn { get { return gameTurn; } set { gameTurn = value;} }

    // Calendar: game starts in 1492 (Columbus reaches the New World), 1 turn = 1 year.
    // From 1600 colonies grow, so each year is split into Spring and Autumn (2 turns per year).
    private const int START_YEAR = 1492;
    private const int SEASON_START_YEAR = 1600;
    
    // Player turn

    [SerializeField] private bool playerTurn = true;
    public bool PlayerTurn { get { return playerTurn; } set { playerTurn = value; } }

    [SerializeField] private int nativeTownNum;

    // Product

    [SerializeField] private ProductData[] productDatas;
    public ProductData[] ProductDatas { get { return productDatas; } }

    // Combat

    [SerializeField] private Unit winner;

    [SerializeField] private Unit loser;

    // Misc

    [SerializeField] private int year = 1600;
    public int Year { get { return year; } set { year = value; } }

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        SetUpFaction();
        SelectPlayerFaction();
        DetermineOcean();
        GenerateAllHexes();

        GenerateAllEuropeanShips();
        GenerateAllEuropeanExploreUnits();
        GenerateAllNativeTowns();
        GenerateAllNativeUnits();

        ShowFirstKingDialogText();
    }

    // Update is called once per frame
    void Update()
    {
        // Script reload during Play mode clears static instances: skip input until they're back
        if (UiManager.instance == null || Keyboard.current == null) return;

        if (Keyboard.current.iKey.wasPressedThisFrame)
        {
            ToggleHexText();
        }

        if (Keyboard.current.tabKey.wasPressedThisFrame)
            SelectNextPlayerUnit();

        if (Keyboard.current.backspaceKey.wasPressedThisFrame)
            EndTurn();

        if (Keyboard.current.eKey.wasPressedThisFrame)
            EuropePanel();

        // R = Resources / production table (P is used by units to clear forest)
        if (Keyboard.current.rKey.wasPressedThisFrame)
            UiManager.instance.CheckProductionPanel();

        // F = Factions / relations table
        if (Keyboard.current.fKey.wasPressedThisFrame)
            UiManager.instance.CheckRelationsPanel();

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            UiManager.instance.ToggleProductionPanel(false);
            UiManager.instance.ToggleRelationsPanel(false);
        }

        // Close the new turn pop-up with Space (Enter is used by units to enter a town)
        if (UiManager.instance.IsNewTurnPanelOpen() && Keyboard.current.spaceKey.wasPressedThisFrame)
            UiManager.instance.ToggleNewTurnPanel(false);
    }

    public void EuropePanel()
    {
        UiManager.instance.CheckEuropePanel();   
    }

    // Hex method

    public void ShowToggleBorder(Unit unit)
    {
        if (unit.Faction == playerFaction)
            unit.ToggleBorder(true, Color.green);
        else 
            unit.ToggleBorder(true, Color.red);

    }

    public void ClearToggleBorder(Unit unit)
    {
        unit.ToggleBorder(false, Color.green);
    }

    public void FocusPlayerUnit(Unit unit)
    {
        ShowToggleBorder(unit);
    }

    public void ClearDarkFogAroundUnit(Unit unit)
    {
        unit.CurHex.DiscoverHex();

        List<Hex> adjHexes = HexCalculator.GetHexAround(allHexes, unit.CurHex);

        foreach (Hex hex in adjHexes)
        {
            hex.DiscoverHex();
        }
    }

    public bool CheckIfHexIsAdjacent(Hex centerHex, Hex targetHex)
    {
        List<Hex> adjHexes = HexCalculator.GetHexAround(allHexes, centerHex);

        return (adjHexes.Contains(targetHex)) ? true : false;
    }

    public bool CheckIfHexAroundHasLand(Hex hex)
    {
        return HexCalculator.CheckIfHexAroundHasLand(allHexes, hex);
    }

    // Event method

    public void CheckIfFoundNewLand(Hex hex)
    {
        if (foundNewLand == false)
        {
            if (CheckIfHexAroundHasLand(hex))
            {
                DialogManager.instance.ToggleNewLandEvent(true);
                foundNewLand = true;
            }            
        }
    }

    public void CheckIfFirstTimeMakeLandfall(Hex hex)
    {
        if (firstTimeMakeLandfall == false 
        && hex.HexType != HexType.Ocean)
        {
            DialogManager.instance.ToggleMakeLandfallEvent(true);
            firstTimeMakeLandfall = true;
        }
    }

    public void CheckIfFirstColonyBuilt(Faction faction)
    {
        if (firstColonyBuilt == false
        && faction == playerFaction)
        {
            // Town is built during the AI phase, so wait and show the panel when the player's turn starts
            showFirstColonyPending = true;
            firstColonyBuilt = true;
        }
    }

    public void CheckIfFirstGoodsToEurope(NavalUnit ship)
    {
        if (firstGoodsToEurope == false
        && ship.Faction == playerFaction
        && ship.CargoList.Exists(cargo => cargo.Quantity > 0))
        {
            DialogManager.instance.ToggleFirstGoodsToEuropeEvent(true);
            firstGoodsToEurope = true;
        }
    }

    // Turn method

    public string GetDateText()
    {
        int yearlyTurns = SEASON_START_YEAR - START_YEAR;

        if (gameTurn < yearlyTurns)
            return $"{START_YEAR + gameTurn}";

        int seasonTurn = gameTurn - yearlyTurns;
        string season = seasonTurn % 2 == 0 ? "Spring" : "Autumn";
        return $"{season} {SEASON_START_YEAR + seasonTurn / 2}";
    }

    public void EndTurn()
    {
        if (curUnit != null)
            curUnit.ToggleBorder(false, Color.green);

        UiManager.instance.CheckActiveUIPanel();

        Debug.Log("EndTurn");
        UiManager.instance.ClearTurnReport(); // start collecting news for the next turn pop-up
        playerTurn = false;
        AiManager.instance.StartAiTurn();
    }

    public void StartNewTuen()
    {
        playerTurn = true;
        SelectPlayerFirstUnit();
        AccumulateStockAllTowns();

        EuropeManager.instance.RandomImmigrantsToNewWorld();

        EuropeManager.instance.UpdateShipInTransitTurn();

        EuropeManager.instance.ConsumeEUStock();

        // Settlements held by an enemy count one more turn (capture / destroy after 2)
        UpdateOccupations();

        // New turn pop-up with the date and this turn's news
        UiManager.instance.ShowNewTurnPanel();

        // First colony was built during the turn change, show it now that it's the player's turn
        if (showFirstColonyPending)
        {
            DialogManager.instance.ToggleFirstColonyEvent(true);
            showFirstColonyPending = false;
        }
    }

    // Unit method

    public void LeaveSeenFogAroundUnit(Unit unit)
    {
        unit.CurHex.SeenHex();

        List<Hex> adjHexes = HexCalculator.GetHexAround(allHexes, unit.CurHex);

        foreach (Hex hex in adjHexes)
        {
            hex.SeenHex();
        }
    }

    public void ClearDarkFogAroundEveryUnit(Faction faction)
    {
        foreach (Unit unit in faction.Units)
        {
            if (!IsOnMap(unit)) continue; // still in Europe / at sea, parked at hex (0,0)
            ClearDarkFogAroundUnit(unit);
        }
    }

    public void CheckUnitClearingLand(Faction faction, Unit unit)
    {
        if (unit.UnitStatus == UnitStatus.Clearing)
        {
            unit.CurHex.ClearForest();

            // Give lumber to our town next to the cleared hex
            foreach (Hex h in HexCalculator.GetHexAround(allHexes, unit.CurHex))
            {
                if (h.HasTown && h.Town.Faction == faction)
                {
                    h.Town.Warehouse[5] += 20; // 5 = Lumber
                    break;
                }
            }

            unit.UnitStatus = UnitStatus.None;
            unit.ChangeStatusIcon();
        }
    }

    public void CheckUnitBuildingSettlement(Faction faction, Unit unit)
    {
        if (unit.UnitStatus == UnitStatus.Building)
        {
            GenerateTown(faction, unit.CurHex);
            CheckIfFirstColonyBuilt(faction);
            unit.UnitStatus = UnitStatus.None;
            unit.ChangeStatusIcon();
        }
    }

    public NavalUnit CheckIfHexHasOurShipToBoard(Hex hex)
    {
        foreach (Unit unit in hex.UnitsInHex)
        {
            if (unit.UnitType == UnitType.Naval && unit.Faction == playerFaction)
            {
                NavalUnit ship = (NavalUnit)unit;
                if (ship.Passengers.Count < ship.CargoHoldNum)
                    return ship;
            }
        }
        return null;
    }

    public bool CheckIfAroundHexHasTown(Hex hex)
    {
        return HexCalculator.CheckIfHexAroundHasTown(allHexes, hex);
    }

    public void CheckUnmetFaction(Unit unit)
    {
        Faction faction = HexCalculator.CheckNeverMetFaction(allHexes, unit);

        if (faction != null)
        {
            CurForeignFaction = faction;
            DialogManager.instance.ToggleForeignDialog(true);
        }
    }

    private Hex FindNearestLandHexToLand(int y)
    {
        int min = oceanEdgeIndex - 3;
        int max = oceanEdgeIndex + 4;

        Hex destHex = null;

        for (int x = min; x <= max; x++)
        {
            if (allHexes[x, y].HexType != HexType.Ocean)
            {
                destHex = allHexes[x, y];
            }
        }
        
        if (destHex == null) return null;

        // one hex east of the coast = ocean the ship can actually reach
        int oceanX = destHex.X + 1;
        if (oceanX >= WIDTH || allHexes[oceanX, y].HexType != HexType.Ocean) return null;

        return allHexes[oceanX, y];
    }

    public void ResetAllUnits(Faction faction)
    {
        foreach (Unit unit in faction.Units)
        {
            CheckUnitClearingLand(faction, unit);
            CheckUnitBuildingSettlement(faction, unit);
            unit.MovePoint = unit.MovePointMax;
        }
    }

    public void SelectAiUnit(Unit unit)
    {
        if (curUnit != null)
            ClearToggleBorder(curUnit);

        curAiUnit = unit;

        FocusPlayerUnit(curAiUnit);
    }

    public void SelectPlayerUnit(Unit unit)
    {
        if (curUnit != null)
        {
            ClearToggleBorder(curUnit);
            curUnit.SetUnitToNormalLayerOrder();

            if (curUnit.UnitStatus == UnitStatus.OnBoard)
                curUnit.gameObject.SetActive(false);
        }

        if (unit.UnitType == UnitType.Land && unit.UnitStatus != UnitStatus.WorkInField)
        {
            unit.gameObject.SetActive(true);
            unit.SetUnitToFrontLayerOrder();
        }
        
        curUnit = unit;
        CameraController.instance.MoveCamera(curUnit.transform.position);

        HideOtherLandUnits(curUnit);
        FocusPlayerUnit(curUnit);
    }

    public void SelectPlayerFirstUnit()
    {
        // First unit that is really on the map (not waiting in Europe)
        foreach (Unit firstUnit in playerFaction.Units)
        {
            if (!IsOnMap(firstUnit)) continue;

            SelectPlayerUnit(firstUnit);
            CameraController.instance.MoveCamera(firstUnit.CurPos);
            return;
        }
    }

    public void HideOtherLandUnits(Unit thisUnit)
    {
        if (thisUnit.CurHex == null) return;

        foreach (Unit other in thisUnit.CurHex.UnitsInHex)
        {
            if (other.UnitType == UnitType.Land && other.Faction == playerFaction)
            {
                if (other != thisUnit) other.gameObject.SetActive(false);
            }
        }
    }

    // Generate Methods

    private void GenerateEuroShip(Faction fact, int yPos)
    {
        int x = WIDTH - 2; // near right edge of the map
        int y = yPos;
        Hex hex = allHexes[x,y];

        GameObject obj = Instantiate(navelUnitPrefab, hex.Pos, Quaternion.identity, fact.UnitParent);
        NavalUnit ship = obj.GetComponent<NavalUnit>();

        ship.UnitInit(this, fact, navalUnitData[0]); // init Caravel
        ship.SetUpPosition(hex);
        fact.Units.Add(ship); //First Unit of European nations is a ship

        if (fact == playerFaction)
        {
            ClearDarkFogAroundUnit(ship);
            SelectPlayerUnit(ship);
            CameraController.instance.MoveCamera(ship.CurPos);
            ship.Visible = true;
        }
        else
        {
            Hex destinationHex = FindNearestLandHexToLand(yPos);
            if (destinationHex != null)
                ship.SetUnitDestination(destinationHex); 
        }
    }

    private void GeneratePassengerUnit(Faction faction, Hex hex, int unitId, bool show, NavalUnit ship)
    {
        GameObject obj = Instantiate(landUnitPrefab, hex.Pos, Quaternion.identity, ship.PassengerParent.transform);
        LandUnit unit = obj.GetComponent<LandUnit>();

        unit.UnitInit(this, UiManager.instance, faction, landUnitData[unitId]);
        unit.SetUpPosition(hex);
        unit.UnitStatus = UnitStatus.OnBoard;
        obj.SetActive(false);

        faction.Units.Add(unit);
        ship.Passengers.Add(unit);
        unit.TransportShip = ship;
    }

    private void GenerateAllEuropeanExploreUnits()
    {
        for (int i = 0; i < 5; i++)
        {
            NavalUnit firstShip = factions[i].Units[0].gameObject.GetComponent<NavalUnit>();

            GeneratePassengerUnit(factions[i], firstShip.CurHex, 1, false, firstShip); // Veteran Soldiers

            GeneratePassengerUnit(factions[i], firstShip.CurHex, 2, false, firstShip); // Hardy Pioneers
        }
    }

    private void GenerateAllEuropeanShips()
    {
        int interval = HEIGHT / 5;
        int n = HEIGHT;

        List<int> spots = new List<int>();

        for (int i = 0; i < 5; i++)
        {
            n -= Random.Range(5, interval);
            spots.Add(n);
        }

        for (int i = 0; i < 5; i++)
        {
            int index = Random.Range(0, spots.Count);
            int yPosition = spots[index];
            spots.RemoveAt(index);

            GenerateEuroShip(factions[i], yPosition);
        }
    }

    public void CheckToGenerateShipFromEurope(NavalUnit ship)
    {
        int y = Random.Range(0, HEIGHT);

        if (!playerFaction.Units.Contains(ship))
        {
            Debug.Log("New Ship");
            GenerateEuroShip(playerFaction, y);
        }
        else
        {
            Debug.Log("Old Ship");
            MoveEuropeanShip(ship);
        }

    }

    private void GenerateAllHexes()
    {
        for (int x = 0; x < WIDTH; x++)
        {
            for (int y = 0; y < HEIGHT; y++)
            {
                Vector3 hexPos = grid.GetCellCenterWorld(new Vector3Int(x, y));

                // Create obj and call hex component to initialize it
                GameObject hexObj = Instantiate(hexPrefab, hexPos, Quaternion.identity, hexParent);
                Hex hex = hexObj.GetComponent<Hex>();

                int n = Random.Range(oceanEdgeIndex - 3, oceanEdgeIndex + 4);

                if (x >= n)
                {
                    hex.HextInit(x,y,hexPos, this, 0); //Ocean
                } else
                {
                    // int i = Random.Range(1, hexData.Length);
                    // hex.HextInit(x,y,hexPos, this, i); // Land

                    GenerateAllBiome(x, y, hex, hexPos); // Land
                }
                

                allHexes[x, y] = hex;
            }
        }
    }

    private void GenerateBiome(int x, int y, Hex hex, Vector3 hexPos, int
    defaultTerrain, List<int> otherTerrains)
    {
        int n = Random.Range(1, 101);

        if (n <= 50)
            hex.HextInit(x, y, hexPos, this, defaultTerrain); // Main Biome Land
        else
        {
            int i = Random.Range(0, otherTerrains.Count);
            hex.HextInit(x, y, hexPos, this, otherTerrains[i]); // Other Biome Land
        }
        
    }

    private void GenerateAllBiome(int x, int y, Hex hex, Vector3 hexPos)
    {
        int n = Random.Range(1, 101);

        // Arctic
        if ((y >= 0 && y < ARCTICSOUTH) || (y >= ARCTICNORTH && y < HEIGHT))
        {
            GenerateBiome(x, y, hex, hexPos, 8, new List<int> { 5 }); // Tundra
        }

        // Tundra
        else if ((y >= ARCTICSOUTH && y < TUNDRASOUTH) || (y >= TUNDRANORTH && y < ARCTICNORTH))
        {
            GenerateBiome(x, y, hex, hexPos, 5, new List<int> { 1 }); // Grassland
        }

        // Grassland
        else if ((y >= TUNDRASOUTH && y < GRASSSOUTH) || (y >= GRASSNORTH && y < TUNDRANORTH))
        {
            GenerateBiome(x, y, hex, hexPos, 1, new List<int> { 2, 5 }); // Prairie, Tundra
        }

        // Prairie
        else if ((y >= GRASSSOUTH && y < PRAIRIESOUTH) || (y >= PRAIRIENORTH && y < GRASSNORTH))
        {
            GenerateBiome(x, y, hex, hexPos, 2, new List<int> { 1, 3, 4 }); // Grassland, Savanna, Plain
        }

        // Savanna
        else if ((y >= PRAIRIESOUTH && y < SAVANNASOUTH) || (y >= SAVANNANORTH && y < PRAIRIENORTH))
        {
            GenerateBiome(x, y, hex, hexPos, 3, new List<int> { 1, 2, 4, 6 }); // Grassland, Prairie, Plain, Desert
        }

        // Tropical
        else if ((y >= SAVANNASOUTH && y < TROPICALSOUTH) || (y >= 30 && y < SAVANNANORTH))
        {
            GenerateBiome(x, y, hex, hexPos, 4, new List<int> { 1, 7 }); // Grassland, Swamp
        }

        //**Special Conditions**
        //Hills
        if (n > 80)
        {
            hex.ClearForest();
            GenerateBiome(x, y, hex, hexPos, 9, new List<int> {10}); // Mountains
        }
    }

    public void GenerateTown(Faction faction, Hex curHex)
    {
        GameObject obj = Instantiate(townPrefab, curHex.Pos,Quaternion.identity, faction.TownParent);
        Town town = obj.GetComponent<Town>();

        town.TownInit(this, faction);
        town.CurHex = curHex;
        town.CurPos = town.CurHex.Pos;
        faction.Towns.Add(town);

        curHex.HasTown = true;
        curHex.Town = town;

        curTown = town;
    }

    public void SetupCurrentTown(Town town)
    {
        curTown = town;
        Hex[] aroundHexes = HexCalculator.GetHexAroundToArray(allHexes, curTown.CurHex);

        UiManager.instance.ToggleTownPanel(true);
        UiManager.instance.SetupCurrentTown(curTown.CurHex, aroundHexes);
    }

    // Historical homelands of each native nation on this map.
    // The map is a simplified Americas: y = 30 is the equator, north is up, the Atlantic is on the east (right).
    // x is given as a fraction of the land width (0 = far west, 1 = east coast).
    private struct NativeRegion
    {
        public float xFrom, xTo;
        public int yFrom, yTo;
        public HexType[] preferred; // terrain the nation favours (e.g. Inca in the Andes hills)

        public NativeRegion(float xFrom, float xTo, int yFrom, int yTo, params HexType[] preferred)
        {
            this.xFrom = xFrom; this.xTo = xTo; this.yFrom = yFrom; this.yTo = yTo; this.preferred = preferred;
        }
    }

    private NativeRegion GetNativeRegion(Nation nation)
    {
        switch (nation)
        {
            case Nation.Huron:    return new NativeRegion(0.55f, 1.00f, 47, 53);                  // Great Lakes forests
            case Nation.Iroquois: return new NativeRegion(0.60f, 1.00f, 41, 47);                  // North-east woodlands
            case Nation.Sioux:    return new NativeRegion(0.15f, 0.55f, 40, 49, HexType.Prairie);  // Great Plains
            case Nation.Apache:   return new NativeRegion(0.00f, 0.35f, 35, 40, HexType.Desert, HexType.Savanna); // South-west
            case Nation.Aztec:    return new NativeRegion(0.15f, 0.55f, 31, 35, HexType.Hills);    // Central Mexico highlands
            case Nation.Maya:     return new NativeRegion(0.60f, 1.00f, 29, 33);                  // Yucatan / Central America
            case Nation.Tupi:     return new NativeRegion(0.65f, 1.00f, 15, 27);                  // Brazil Atlantic coast
            case Nation.Inca:     return new NativeRegion(0.00f, 0.30f, 12, 26, HexType.Hills);    // Andes mountains
            default:              return new NativeRegion(0.00f, 1.00f, 0, HEIGHT - 1);           // anywhere
        }
    }

    private void GenerateAllNativeTowns()
    {
        int landMax = oceanEdgeIndex - 4; // last column that is always land

        foreach (Faction faction in factions)
        {
            if (faction.IsEuropean) continue;

            NativeRegion region = GetNativeRegion(faction.Nation);
            int xMin = Mathf.RoundToInt(region.xFrom * landMax);
            int xMax = Mathf.RoundToInt(region.xTo * landMax);

            nativeTownNum = Random.Range(5, 10);
            int built = 0;

            for (int attempt = 0; attempt < 80 && built < nativeTownNum; attempt++)
            {
                int x = Random.Range(xMin, xMax + 1);
                int y = Random.Range(region.yFrom, region.yTo + 1);
                Hex hex = allHexes[x, y];

                if (hex.HexType == HexType.Mountain || hex.HexType == HexType.Ocean || hex.HexType == HexType.Arctic)
                    continue;

                if (hex.HasTown || HexCalculator.CheckIfHexAroundHasTown(allHexes, hex))
                    continue;

                // Favour the nation's home terrain: reject other terrain half of the time during early attempts
                if (region.preferred.Length > 0 && attempt < 40
                    && System.Array.IndexOf(region.preferred, hex.HexType) < 0 && Random.value < 0.5f)
                    continue;

                GenerateTown(faction, hex);
                built++;
            }
        }
    }

    private void GenerateLandUnit(Faction faction, Hex hex, int unitId, bool show)
    {
        GameObject obj = Instantiate(landUnitPrefab, hex.Pos, Quaternion.identity, faction.UnitParent);
        LandUnit unit = obj.GetComponent<LandUnit>();

        unit.UnitInit(this, UiManager.instance, faction, landUnitData[unitId]);
        unit.SetUpPosition(hex);
        unit.ShowHideSprite(show);

        faction.Units.Add(unit);
    }

    private void GenerateAllNativeUnits()
    {
        for (int i = 5; i < factions.Length; i++)
        {
            foreach (Town town in factions[i].Towns)
            {
                int id = factions[i].IsTropicalNative ? 4 : 3; //Tropical or Plain Indians

                GenerateLandUnit(factions[i], town.CurHex, id, false);
            }
        }
    }

    private void DetermineOcean()
    {
        oceanEdgeIndex = WIDTH - Random.Range(7, 10);
    }

    // Faction Methods

    private void SetUpFaction()
    {
        for (int i = 0; i < factions.Length; i++)
        {
            factions[i].FactionInit(factionData[i]);
        }
    }

    public void SelectPlayerFaction(int index = 0)
    {
        int i = Settings.playerNationId;
        playerFaction = factions[i];
    }

    // Helper Methods

    
    private void ToggleHexText()
    {
        foreach (Hex hex in allHexes)
            hex.ToggleBasicText(!showingText);

        showingText = !showingText;
    }

    private int FindIndexOfCurUnit()
    {
        if (playerFaction.Units.Contains(curUnit))
        {
            for (int i = 0; i < playerFaction.Units.Count; i++)
            {
                if (curUnit == playerFaction.Units[i])
                    return i;
            }
            return -1;
        }
        else
            return -1;
    }

    private void SelectNextPlayerUnit()
    {
        int count = playerFaction.Units.Count;
        int start = FindIndexOfCurUnit();

        // Skip units that are not on the map (waiting in Europe, sailing, hidden)
        for (int step = 1; step <= count; step++)
        {
            int i = ((start + step) % count + count) % count;
            if (IsOnMap(playerFaction.Units[i]))
            {
                SelectPlayerUnit(playerFaction.Units[i]);
                return;
            }
        }
    }

    // Is this unit actually standing in the New World? (not in Europe, not at sea between continents)
    private bool IsOnMap(Unit u)
    {
        if (u == null) return false;

        if (u.UnitType == UnitType.Naval)
            return IsShipOnMap((NavalUnit)u);

        LandUnit land = (LandUnit)u;
        if (EuropeManager.instance.LandUnitsInEurope.Contains(land)) return false; // waiting at the docks

        // Passenger: only on the map if its ship is (a ship docked in / sailing from Europe still sits at hex 0,0)
        if (land.UnitStatus == UnitStatus.OnBoard)
            return land.TransportShip != null && IsShipOnMap(land.TransportShip);

        if (land.UnitStatus == UnitStatus.Hidden) return false; // bought / immigrant, parked at hex (0,0)
        return land.CurHex != null;
    }

    private bool IsShipOnMap(NavalUnit ship)
    {
        if (ship == null || ship.CurHex == null) return false;

        EuropeManager eu = EuropeManager.instance;
        if (eu.ShipsInEurope.Contains(ship)) return false;
        if (eu.ShipsToEurope.Exists(t => t.Ship == ship)) return false;
        if (eu.ShipsFromEurope.Exists(t => t.Ship == ship)) return false;
        return true;
    }

    // Resource Medthod

    // Which product an expert on this hex doubles (-1 = none)
    public int GetIfProductIDDoubledFromExpert(Hex hex)
    {
        LandUnit landUnit = (LandUnit)hex.Labor;
        if (landUnit == null)
            return -1;

        int productID = -1;

        switch (landUnit.LandUnitType)
        {
            case LandUnitType.Farmers:
                if (hex.HexType != HexType.Ocean)
                    productID = 0;//Corn
                break;
            case LandUnitType.Fishermen:
                if (hex.HexType == HexType.Ocean)
                    productID = 0;//Fish
                break;
            case LandUnitType.SugarPlanters:
                productID = 1;
                break;
            case LandUnitType.TobaccoPlanters:
                productID = 2;
                break;
            case LandUnitType.CottonPlanters:
                productID = 3;
                break;
            case LandUnitType.FurTrappers:
                productID = 4;
                break;
            case LandUnitType.Lumberjacks:
                productID = 5;
                break;
            case LandUnitType.OreMiners:
                productID = 6;
                break;
            case LandUnitType.SilverMiners:
                productID = 7;
                break;
            case LandUnitType.Ranchers:
                productID = 8;
                break;
            case LandUnitType.RumDistillers:
                productID = 9;
                break;
            case LandUnitType.Tobacconists:
                productID = 10;
                break;
            case LandUnitType.CottonWeavers:
                productID = 11;
                break;
            case LandUnitType.FurTraders:
                productID = 12;
                break;
            case LandUnitType.Blacksmiths:
                productID = 14;
                break;
            case LandUnitType.Gunsmiths:
                productID = 15;
                break;
            case LandUnitType.Carpenters:
                productID = 16;//Hammers
                break;
            case LandUnitType.FirebrandPreachers:
                productID = 17;//Crosses
                break;
            case LandUnitType.Statesmen:
                productID = 18;//Bells
                break;
        }
        return productID;
    }

    public void AccumulateStockAllTowns()
    {
        for (int i = 0; i < factions.Length; i++)
        {
            for (int j = 0; j < factions[i].Towns.Count; j++)
            {
                factions[i].Towns[j].AccumulateToWarehouse();
            }
        }
    }

    // Ship to Europe

    public void CheckShipToEurope()
    {
        foreach (Unit unit in playerFaction.Units)
        {
            if (unit.UnitType == UnitType.Naval && unit.CurHex != null)
            {
                if (unit.CurHex.X == WIDTH - 1)
                {
                    NavalUnit ship = (NavalUnit)unit;
                    CameraController.instance.MoveCamera(unit.CurPos);

                    EuropeManager.instance.QuestionGoToEurope(ship);
                }
            }
        }
    }

    private void MoveEuropeanShip(NavalUnit ship)
    {
        int x = WIDTH - 2; // near right edge of a map
        int y = Random.Range(0, HEIGHT);
        Hex hex = allHexes[x, y];

        Debug.Log($"Position: {hex.Pos}");

        ship.SetUpPosition(hex);
        ship.gameObject.SetActive(true);
        ship.gameObject.transform.position = ship.CurPos;
        if (ship.UnitStatus == UnitStatus.Hidden)
            ship.UnitStatus = UnitStatus.None; // bought ship is now a normal ship on the map

        // passengers arrive on the map with the ship
        foreach (LandUnit passenger in ship.Passengers)
            passenger.SetUpPosition(hex);

        ClearDarkFogAroundUnit(ship);
        SelectPlayerUnit(ship);
        CameraController.instance.MoveCamera(ship.CurPos);
        ship.Visible = true;
    }

    // Price, Purchase / train unit

    //Ship bought from Europe in Map01 as hidden ship at x, y (0, 0)
    public NavalUnit GenerateHiddenShip(int id)
    {
        Hex hex = allHexes[0, 0];

        GameObject obj = Instantiate(navelUnitPrefab, hex.Pos, Quaternion.identity, playerFaction.UnitParent);
        NavalUnit ship = obj.GetComponent<NavalUnit>();

        ship.UnitInit(this, playerFaction, navalUnitData[id]);
        ship.SetUpPosition(hex);
        playerFaction.Units.Add(ship);
        ship.UnitStatus = UnitStatus.Hidden;

        return ship;
    }

    public bool CheckShipPriceAndMoney(int i)
    {
        if (playerFaction.Money < navalUnitData[i].price)
            return false;
        else
            return true;
    }

    public void PayShipPrice(int i)
    {
        playerFaction.Money -= navalUnitData[i].price;
    }

    public void CheckIfPassengerReadyToBoardShip(NavalUnit ship, Hex hex, Faction faction)
    {
        List<Unit> unitsToRemove = new List<Unit>();

        foreach (Unit unit in hex.UnitsInHex)
        {
            if (unit.UnitType == UnitType.Land && unit.UnitStatus == UnitStatus.OnBoard)
            {
                if ((ship.Passengers.Count + ship.CargoList.Count) < ship.CargoHoldNum)
                {
                    LandUnit landUnit = (LandUnit)unit;
                    landUnit.BoardingShip(ship);
                    landUnit.gameObject.SetActive(false);
                    unitsToRemove.Add(unit);
                }
            }
        }

        foreach (Unit unit in unitsToRemove)
            hex.UnitsInHex.Remove(unit);
    }

    public void CheckPassengerArriving(NavalUnit ship, Hex hex, Faction faction)
    {
        foreach (LandUnit unit in ship.Passengers)
        {
            //ArriveAtPort
            unit.UnitStatus = UnitStatus.None;
            unit.ChangeStatusIcon();
            unit.transform.parent = faction.UnitParent.transform;
            unit.TransportShip = null;
        }
        ship.Passengers.Clear();
    }

    public bool CheckLandUnitPriceAndMoney(int i)
    {
        if (playerFaction.Money < landUnitData[i].price)
            return false;
        else
            return true;
    }

    // Land Unit bought from Europe in Map01 as hidden

    public LandUnit GenerateHiddenLandUnit(int id)
    {
        Hex hex = allHexes[0,0];

        GameObject obj = Instantiate(landUnitPrefab, hex.Pos, Quaternion.identity, playerFaction.UnitParent);
        LandUnit unit = obj.GetComponent<LandUnit>();

        unit.UnitInit(this, UiManager.instance, playerFaction, landUnitData[id]);
        unit.SetUpPosition(hex);
        playerFaction.Units.Add(unit);
        unit.UnitStatus = UnitStatus.Hidden;

        return unit;
    }

    public void PayUnitPrice(int i)
    {
        playerFaction.Money -= landUnitData[i].price;
    }

    // Combat

    // Undefended town of a nation we're at peace with: ask to declare war first (no unit to attack)
    public void ToDeclareWarOnTownOwner(Faction owner)
    {
        curForeignFaction = owner;
        curTarget = null;
        DialogManager.instance.ToggleArmyDialog(true);
        DialogManager.instance.WhetherToDeclareWarOnNation();
    }

    public void ToAttackNationAtPeace(Unit defender)
    {
        if (defender.Faction != null)
        {
            curForeignFaction = defender.Faction;
            curTarget = defender;
            DialogManager.instance.ToggleArmyDialog(true);
            DialogManager.instance.WhetherToDeclareWarOnNation();
        }
    }

    private IEnumerator ShowCausaltyReportWait(float seconds)
    {
        // attacking animation
        yield return new WaitForSeconds(seconds);
        Debug.Log("Show combat Dialog");
        DialogManager.instance.ToggleCombatPanel(true);
    }

    private void CalculateCombatLogic(Unit ourUnit, Unit enemyUnit)
    {
        if (ourUnit.Strength > enemyUnit.Strength)
        {
            winner = ourUnit;
            loser = enemyUnit;
        } 
        else if (ourUnit.Strength < enemyUnit.Strength)
        {
            winner = enemyUnit;
            loser = ourUnit;
        }
        else // draw 
        {
            int n = Random.Range(0,2);

            if (n == 0)
            {
                winner = ourUnit;
                loser = enemyUnit;
            }
            else
            {
                winner = enemyUnit;
                loser = ourUnit;
            }
        }
    }

    public void SetupDeadUnit(Unit deadUnit)
    {
        Faction faction = deadUnit.Faction;
        Hex hex = deadUnit.CurHex;

        if (deadUnit.UnitType == UnitType.Naval)
        {
            NavalUnit ship = (NavalUnit)deadUnit;

            foreach (LandUnit passenger in ship.Passengers)
            {
                if (hex.UnitsInHex.Contains(passenger))
                    hex.UnitsInHex.Remove(passenger);

                faction.Units.Remove(passenger);
                Destroy(passenger.gameObject);
            }
        }

        if (hex.UnitsInHex.Contains(deadUnit))
            hex.UnitsInHex.Remove(deadUnit);

        faction.Units.Remove(deadUnit);
        Destroy(deadUnit.gameObject);
    }

    private IEnumerator ShowUnitDies(float seconds, Unit winner, Unit loser)
    {
        yield return new WaitForSeconds(seconds);
        Debug.Log("Hide Combat Dialog");
        DialogManager.instance.ToggleCombatPanel(false);

        // loser dies animation
        Debug.Log("Animation");

        SetupDeadUnit(loser);

        if (curUnit == loser)
        {
            curUnit = null;
            SelectPlayerFirstUnit();
        }

        DialogManager.instance.ShowCombatResult(winner, loser);
    }

    private void ShowMilitaryResultDialog()
    {
        DialogManager.instance.ShowCombatResult(winner, loser);
    }

    public void StartCombat(Unit attacker, Unit defender)
    {
        AiManager.instance.OnAttack(attacker.Faction, defender.Faction); // attacks hurt relations

        DialogManager.instance.CombatAnalysisInit(attacker, defender);
        StartCoroutine(ShowCausaltyReportWait(0.5f));

        CalculateCombatLogic(attacker, defender);

        StartCoroutine(ShowUnitDies(4f, winner, loser));
    }

    // ===================================================================== Occupation
    // A settlement is taken by standing in it for OCCUPY_TURNS turns while at war and with no defenders left.
    // European colony taken by a European nation -> captured. Native village, or any town taken by natives -> destroyed.

    private const int OCCUPY_TURNS = 2;
    private Dictionary<Town, Faction> occupier = new Dictionary<Town, Faction>();
    private Dictionary<Town, int> occupyTurns = new Dictionary<Town, int>();
    private bool occupyHintShown = false;

    private static bool WillCapture(Faction attacker, Town town)
    {
        return attacker.IsEuropean && town.Faction.IsEuropean;
    }

    // Called when any land unit stops on a hex
    public void CheckEnterEnemyTown(Unit unit, Hex hex)
    {
        if (!hex.HasTown || hex.Town == null || hex.Town.Faction == unit.Faction) return;
        if (unit.Faction != playerFaction || occupyHintShown) return;

        occupyHintShown = true;
        Town town = hex.Town;
        string owner = AiManager.NationName(town.Faction.Nation);

        curTarget = null; // Okay on the Army dialog must not start an attack
        DialogManager.instance.ShowArmyNotice(WillCapture(unit.Faction, town)
            ? $"Hold this {owner} colony for <color=yellow>{OCCUPY_TURNS} turns</color> to capture it!"
            : $"Hold this {owner} village for <color=yellow>{OCCUPY_TURNS} turns</color> to burn it. Natives will remember.");
    }

    // The faction holding this town right now (at war with the owner, no owner units on the hex), or null
    private Faction GetOccupier(Town town)
    {
        Faction found = null;
        foreach (Unit u in town.CurHex.UnitsInHex)
        {
            if (u == null || u.UnitType != UnitType.Land) continue;
            if (u.Faction == town.Faction) return null; // still defended
            if (AiManager.instance.AtWar(u.Faction, town.Faction)) found = u.Faction;
        }
        return found;
    }

    private void UpdateOccupations()
    {
        foreach (Faction owner in factions)
        {
            foreach (Town town in new List<Town>(owner.Towns))
            {
                if (town == null || town.CurHex == null) continue;

                Faction occ = GetOccupier(town);
                if (occ == null)
                {
                    occupier.Remove(town);
                    occupyTurns.Remove(town);
                    continue;
                }

                if (!occupier.TryGetValue(town, out Faction prev) || prev != occ)
                {
                    occupier[town] = occ;
                    occupyTurns[town] = 0;
                }
                occupyTurns[town]++;

                string ownerName = AiManager.NationName(owner.Nation);
                string occName = AiManager.NationName(occ.Nation);
                string what = owner.IsEuropean ? "colony" : "village";

                if (occupyTurns[town] < OCCUPY_TURNS)
                {
                    if (occ == playerFaction)
                        UiManager.instance.AddTurnReport($"Our troops hold the {ownerName} {what} ({occupyTurns[town]}/{OCCUPY_TURNS} turns).");
                    else if (owner == playerFaction)
                        UiManager.instance.AddTurnReport($"<color=#FF6A5A>The {occName} are occupying one of our colonies! ({occupyTurns[town]}/{OCCUPY_TURNS})</color>");
                    continue;
                }

                occupier.Remove(town);
                occupyTurns.Remove(town);

                if (WillCapture(occ, town)) CaptureTown(town, occ);
                else DestroyTown(town, occ);

                CheckFactionEliminated(owner);
            }
        }
    }

    private void CaptureTown(Town town, Faction newOwner)
    {
        Faction oldOwner = town.Faction;
        oldOwner.Towns.Remove(town);
        newOwner.Towns.Add(town);
        town.ChangeOwner(newOwner);
        town.transform.SetParent(newOwner.TownParent);

        if (newOwner == playerFaction)
            UiManager.instance.AddTurnReport($"<color=#7CFC7C>We have captured the {AiManager.NationName(oldOwner.Nation)} colony!</color>");
        else if (oldOwner == playerFaction)
            UiManager.instance.AddTurnReport($"<color=#FF6A5A>The {AiManager.NationName(newOwner.Nation)} have captured one of our colonies!</color>");
        else if (oldOwner.MetByPlayer || newOwner.MetByPlayer)
            UiManager.instance.AddTurnReport($"The {AiManager.NationName(newOwner.Nation)} captured a {AiManager.NationName(oldOwner.Nation)} colony.");
    }

    private void DestroyTown(Town town, Faction attacker)
    {
        Faction owner = town.Faction;
        Hex hex = town.CurHex;
        bool nativeVillage = !owner.IsEuropean;

        owner.Towns.Remove(town);
        hex.HasTown = false;
        hex.Town = null;
        if (curTown == town) curTown = null;
        Destroy(town.gameObject);

        // Burning a native village angers every native nation
        if (nativeVillage)
            AiManager.instance.OnVillageDestroyed(attacker);

        if (attacker == playerFaction)
        {
            int loot = nativeVillage ? 100 : 200;
            attacker.Money += loot;
            UiManager.instance.AddTurnReport(nativeVillage
                ? $"The {AiManager.NationName(owner.Nation)} village was destroyed (+{loot} gold). <color=#FF6A5A>All native nations distrust us now.</color>"
                : $"The {AiManager.NationName(owner.Nation)} colony was burned (+{loot} gold).");
        }
        else if (owner == playerFaction)
            UiManager.instance.AddTurnReport($"<color=#FF6A5A>The {AiManager.NationName(attacker.Nation)} have burned one of our colonies!</color>");
        else if (owner.MetByPlayer || attacker.MetByPlayer)
            UiManager.instance.AddTurnReport($"The {AiManager.NationName(attacker.Nation)} destroyed a {AiManager.NationName(owner.Nation)} settlement.");
    }

    private void CheckFactionEliminated(Faction f)
    {
        if (f == playerFaction) return;
        if (f.Towns.Count > 0 || f.Units.Count > 0) return;

        if (f.MetByPlayer)
            UiManager.instance.AddTurnReport($"The {AiManager.NationName(f.Nation)} have been eliminated.");
    }

    // AI vs AI battle: same strength rule, no combat panel, result goes to the new turn news
    public void ResolveAiCombat(Unit attacker, Unit defender)
    {
        AiManager.instance.OnAttack(attacker.Faction, defender.Faction);
        attacker.MovePoint = 0;

        CalculateCombatLogic(attacker, defender);
        Unit won = winner;
        Unit lost = loser;

        if (attacker.Faction.MetByPlayer || defender.Faction.MetByPlayer)
            UiManager.instance.AddTurnReport(
                $"Battle: the {AiManager.NationName(won.Faction.Nation)} {won.UnitName} defeated the {AiManager.NationName(lost.Faction.Nation)} {lost.UnitName}.");

        SetupDeadUnit(lost);
    }

    // Dialog

    public void ShowFirstKingDialogText()
    {
        DialogManager.instance.ShowFirstKingQuestionDialogText();
    }
}
