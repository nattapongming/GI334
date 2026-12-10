using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class AiManager : MonoBehaviour
{
    public static AiManager instance;

    // Diplomacy -------------------------------------------------------------
    // relation score between every pair of factions (index = position in GameManager.Factions), -100..100
    private int[,] relation;
    private bool[,] atWar;      // AI vs AI wars (wars with the player use Faction.AtPeaceWithPlayer)
    private int[,] warTurns;    // how long a war has lasted
    private int[,] lastCombat;  // game turn of the last battle between two factions
    private bool initialized;

    private const int DECLARE_WAR_SCORE = -60;   // this hostile (and strong enough) -> war
    private const int MAKE_PEACE_SCORE = -20;    // war weariness brought it back to here -> peace
    private const int MIN_WAR_TURNS = 10;        // a war lasts at least this long
    private const int MAX_WAR_TURNS = 25;        // no war lasts forever
    private const int CALM_TURNS = 3;            // no peace within this many turns of a battle
    private const int WAR_DECLARED_PENALTY = -40;
    private const int PLAYER_PEACE_TURNS = 20;   // AI won't declare war on the player before this turn
    private const int ENGAGE_RANGE = 6;          // hexes: AI units hunt enemies this close

    private float hexStep;      // world distance between two neighbouring hexes

    void Awake()
    {
        instance = this;
    }

    // ===================================================================== Diplomacy

    private void EnsureInit()
    {
        if (initialized) return;

        Faction[] factions = GameManager.instance.Factions;
        int n = factions.Length;
        relation = new int[n, n];
        atWar = new bool[n, n];
        warTurns = new int[n, n];
        lastCombat = new int[n, n];

        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                relation[i, j] = (i == j) ? 100 : HistoricalAttitude(factions[i].Nation, factions[j].Nation);

        initialized = true;
    }

    private int Index(Faction f)
    {
        return System.Array.IndexOf(GameManager.instance.Factions, f);
    }

    // Starting attitude between two nations, based on their real history (1500s - 1600s)
    public static int HistoricalAttitude(Nation a, Nation b)
    {
        if (a == b) return 100;

        switch (Pair(a, b))
        {
            // Europeans
            case "England-France":      return -40; // long rivalry, wars over North America
            case "England-Spain":       return -40; // Anglo-Spanish War, the Armada (1588)
            case "France-Spain":        return -20; // Italian wars, rival empires
            case "England-Netherland":  return -10; // Anglo-Dutch trade wars
            case "Netherland-Spain":    return -50; // Eighty Years' War for Dutch independence
            case "Netherland-Portugal": return -30; // Dutch-Portuguese war over Brazil
            case "Portugal-Spain":      return 20;  // Iberian Union (1580-1640)
            case "France-Netherland":   return 10;

            // Europeans and natives
            case "France-Huron":        return 40;  // fur-trade allies
            case "France-Iroquois":     return -40; // the French armed the Huron against them
            case "England-Iroquois":    return 30;  // Covenant Chain alliance
            case "Netherland-Iroquois": return 30;  // trade at Fort Orange
            case "Apache-Spain":        return -40; // raids on Spanish New Mexico
            case "Aztec-Spain":         return -60; // conquest of Tenochtitlan (1521)
            case "Inca-Spain":          return -60; // conquest of the Inca empire (1532)
            case "Maya-Spain":          return -40; // long resistance in Yucatan
            case "Portugal-Tupi":       return -20; // slave raids on the Brazilian coast
            case "France-Tupi":         return 30;  // France Antarctique alliance (1555)

            // Natives
            case "Huron-Iroquois":      return -60; // Beaver Wars
            case "Apache-Sioux":        return -10;
            case "Aztec-Maya":          return -10;

            default:                    return 0;
        }
    }

    private static string Pair(Nation a, Nation b)
    {
        string x = a.ToString(), y = b.ToString();
        return string.CompareOrdinal(x, y) < 0 ? x + "-" + y : y + "-" + x;
    }

    private void ChangeRelation(Faction a, Faction b, int amount)
    {
        int i = Index(a), j = Index(b);
        if (i < 0 || j < 0 || i == j) return;
        int v = Mathf.Clamp(relation[i, j] + amount, -100, 100);
        relation[i, j] = v;
        relation[j, i] = v;
    }

    public bool AtWar(Faction a, Faction b)
    {
        if (a == null || b == null || a == b) return false;
        EnsureInit();

        Faction player = GameManager.instance.PlayerFaction;
        if (a == player) return !b.AtPeaceWithPlayer;
        if (b == player) return !a.AtPeaceWithPlayer;

        return atWar[Index(a), Index(b)];
    }

    private void SetWar(Faction a, Faction b, bool war)
    {
        Faction player = GameManager.instance.PlayerFaction;
        int i = Index(a), j = Index(b);

        if (a == player) b.AtPeaceWithPlayer = !war;
        else if (b == player) a.AtPeaceWithPlayer = !war;
        else
        {
            atWar[i, j] = war;
            atWar[j, i] = war;
        }

        warTurns[i, j] = 0;
        warTurns[j, i] = 0;
    }

    // Called by GameManager whenever a combat starts (player or AI)
    public void OnAttack(Faction attacker, Faction defender)
    {
        EnsureInit();
        ChangeRelation(attacker, defender, -25);
        MarkCombat(attacker, defender);

        Faction player = GameManager.instance.PlayerFaction;
        if (attacker != player && defender != player && !AtWar(attacker, defender))
            SetWar(attacker, defender, true);
    }

    // The player declared war through a dialog: the relation drops and the war clock starts from zero
    public void OnWarDeclared(Faction a, Faction b)
    {
        EnsureInit();
        int i = Index(a), j = Index(b);
        if (i < 0 || j < 0 || i == j) return;

        ChangeRelation(a, b, WAR_DECLARED_PENALTY);
        warTurns[i, j] = 0; warTurns[j, i] = 0;
        MarkCombat(a, b);
    }

    private void MarkCombat(Faction a, Faction b)
    {
        int i = Index(a), j = Index(b);
        if (i < 0 || j < 0) return;
        int turn = GameManager.instance.GameTurn;
        lastCombat[i, j] = turn; lastCombat[j, i] = turn;
    }

    // Is either side standing inside the other's settlement right now?
    private bool IsOccupying(Faction a, Faction b)
    {
        foreach (Town t in a.Towns)
            if (t != null && t.CurHex != null && t.CurHex.UnitsInHex.Exists(u => u != null && u.Faction == b)) return true;
        foreach (Town t in b.Towns)
            if (t != null && t.CurHex != null && t.CurHex.UnitsInHex.Exists(u => u != null && u.Faction == a)) return true;
        return false;
    }

    // Someone burned a native village: every native nation remembers it
    public void OnVillageDestroyed(Faction attacker)
    {
        EnsureInit();
        foreach (Faction f in GameManager.instance.Factions)
            if (!f.IsEuropean && f != attacker) ChangeRelation(attacker, f, -30);
    }

    // Once per AI turn: scores drift, borders create tension, wars start and end
    private void UpdateDiplomacy()
    {
        EnsureInit();

        GameManager gameMgr = GameManager.instance;
        Faction[] factions = gameMgr.Factions;
        Faction player = gameMgr.PlayerFaction;

        for (int i = 0; i < factions.Length; i++)
        {
            for (int j = i + 1; j < factions.Length; j++)
            {
                Faction a = factions[i], b = factions[j];
                if (a.Units.Count == 0 && a.Towns.Count == 0) continue; // eliminated
                if (b.Units.Count == 0 && b.Towns.Count == 0) continue;

                bool playerPair = (a == player || b == player);
                Faction ai = (a == player) ? b : a;
                if (playerPair && !ai.MetByPlayer) continue; // AI can't feel anything about someone it never met

                bool war = AtWar(a, b);
                bool near = AreNear(a, b, 3);
                int baseScore = HistoricalAttitude(a.Nation, b.Nation);

                if (war)
                {
                    warTurns[i, j]++; warTurns[j, i]++;
                    if (warTurns[i, j] > MIN_WAR_TURNS / 2)
                        ChangeRelation(a, b, 1); // war weariness grows slowly once the war drags on
                }
                else
                {
                    // memory fades back toward the historical attitude
                    if (relation[i, j] < baseScore) ChangeRelation(a, b, 1);
                    else if (relation[i, j] > baseScore) ChangeRelation(a, b, -1);

                    if (near) ChangeRelation(a, b, -2); // border tension
                }

                // Declare war
                if (!war && near && relation[i, j] <= DECLARE_WAR_SCORE)
                {
                    if (playerPair && gameMgr.GameTurn < PLAYER_PEACE_TURNS) continue;

                    Faction attacker = playerPair ? ai : (Strength(a) >= Strength(b) ? a : b);
                    Faction target = attacker == a ? b : a;

                    if (Strength(attacker) >= Strength(target) * 0.8f)
                    {
                        SetWar(a, b, true);
                        ReportWar(attacker, target, true);
                    }
                }
                // Make peace: only after a long war, a few quiet turns and no settlement under occupation
                else if (war
                    && warTurns[i, j] >= MIN_WAR_TURNS
                    && gameMgr.GameTurn - lastCombat[i, j] >= CALM_TURNS
                    && !IsOccupying(a, b)
                    && (relation[i, j] >= MAKE_PEACE_SCORE || warTurns[i, j] >= MAX_WAR_TURNS))
                {
                    SetWar(a, b, false);
                    ChangeRelation(a, b, 10);
                    ReportWar(a, b, false);
                }
            }
        }
    }

    private void ReportWar(Faction a, Faction b, bool war)
    {
        Faction player = GameManager.instance.PlayerFaction;
        string an = NationName(a.Nation), bn = NationName(b.Nation);

        if (a == player || b == player)
        {
            Faction other = a == player ? b : a;
            UiManager.instance.AddTurnReport(war
                ? $"<color=#FF6A5A>The {NationName(other.Nation)} have declared war on us!</color>"
                : $"<color=#7CFC7C>We have made peace with the {NationName(other.Nation)}.</color>");
            return;
        }

        // Only news about nations we know
        if (!a.MetByPlayer && !b.MetByPlayer) return;

        UiManager.instance.AddTurnReport(war
            ? $"The {an} and the {bn} are now at war."
            : $"The {an} and the {bn} have made peace.");
    }

    public static string NationName(Nation nation)
    {
        return nation == Nation.Netherland ? "Netherlands" : nation.ToString();
    }

    private int Strength(Faction f)
    {
        int s = 0;
        foreach (Unit u in f.Units) if (u != null) s += u.Strength;
        return s + f.Towns.Count * 2;
    }

    private bool AreNear(Faction a, Faction b, int hexes)
    {
        float range = hexes * HexStep() + 0.01f;

        List<Vector2> posA = Positions(a);
        List<Vector2> posB = Positions(b);

        foreach (Vector2 pa in posA)
            foreach (Vector2 pb in posB)
                if (Vector2.Distance(pa, pb) <= range) return true;

        return false;
    }

    private List<Vector2> Positions(Faction f)
    {
        List<Vector2> list = new List<Vector2>();
        foreach (Unit u in f.Units) if (u != null && u.CurHex != null) list.Add(u.CurHex.Pos);
        foreach (Town t in f.Towns) if (t != null && t.CurHex != null) list.Add(t.CurHex.Pos);
        return list;
    }

    private float HexStep()
    {
        if (hexStep > 0) return hexStep;

        Hex[,] hexes = GameManager.instance.AllHexes;
        Hex center = hexes[1, 1];
        List<Hex> around = HexCalculator.GetHexAround(hexes, center);
        hexStep = around.Count > 0 ? Vector2.Distance(center.Pos, around[0].Pos) : 1f;
        return hexStep;
    }

    // ===================================================================== Unit behaviour

    // Returns true if this unit attacked one of the player's units (so we wait for the combat panel)
    private bool AutoMoveToHex(Unit unit)
    {
        unit.ShowHideSprite(true);

        if (unit.CurHex == null) return false;

        if (unit.UnitType == UnitType.Land && unit.Strength > 0)
        {
            // Occupying an enemy settlement: hold position until it falls
            Town here = unit.CurHex.Town;
            if (unit.CurHex.HasTown && here != null && here.Faction != unit.Faction && AtWar(unit.Faction, here.Faction))
                return false;

            // Land units at war go after the nearest enemy close by
            Unit enemy = FindNearestEnemy(unit);
            if (enemy != null)
                return Engage(unit, enemy);

            // No enemy troops around: march on an undefended enemy settlement
            Town target = FindUndefendedEnemyTown(unit);
            if (target != null)
            {
                StepToward(unit, target.CurHex, true);
                return false;
            }
        }

        if (unit.DestinationOnHex != null)
            unit.CheckMoveToDestination();
        else
            RandomMoveOneHex(unit);

        return false;
    }

    private Unit FindNearestEnemy(Unit unit)
    {
        float range = ENGAGE_RANGE * HexStep() + 0.01f;
        Unit best = null;
        float bestDist = float.MaxValue;

        foreach (Faction f in GameManager.instance.Factions)
        {
            if (f == unit.Faction || !AtWar(unit.Faction, f)) continue;

            foreach (Unit other in f.Units)
            {
                if (other == null || other.CurHex == null || other.UnitType != UnitType.Land) continue;
                if (other.UnitStatus == UnitStatus.OnBoard || other.UnitStatus == UnitStatus.Hidden) continue;

                float d = Vector2.Distance(unit.CurHex.Pos, other.CurHex.Pos);
                if (d <= range && d < bestDist) { bestDist = d; best = other; }
            }
        }
        return best;
    }

    private bool Engage(Unit unit, Unit enemy)
    {
        Hex[,] hexes = GameManager.instance.AllHexes;
        bool adjacent = HexCalculator.GetHexAround(hexes, unit.CurHex).Contains(enemy.CurHex);

        if (adjacent)
        {
            // Only attack when we have a fair chance; otherwise hold position
            if (unit.Strength < enemy.Strength || enemy.CurHex.MoveCost > unit.MovePoint) return false;

            bool vsPlayer = enemy.Faction == GameManager.instance.PlayerFaction;

            if (vsPlayer)
            {
                unit.AttackUnit(enemy.CurHex, enemy); // full combat panel for the player
                return true;
            }

            GameManager.instance.ResolveAiCombat(unit, enemy); // AI vs AI: resolved quietly
            return false;
        }

        StepToward(unit, enemy.CurHex, false);
        return false;
    }

    // Move one hex closer to 'goal'. allowEnterGoal lets the unit step onto the goal hex itself (an empty enemy town).
    private void StepToward(Unit unit, Hex goal, bool allowEnterGoal)
    {
        Hex bestHex = null;
        float bestDist = Vector2.Distance(unit.CurHex.Pos, goal.Pos);

        foreach (Hex hex in HexCalculator.GetHexAround(GameManager.instance.AllHexes, unit.CurHex))
        {
            if (hex.MoveCost > unit.MovePoint) continue;
            if (hex.HexType == HexType.Ocean) continue;
            if (hex.UnitsInHex.Exists(u => u.Faction != unit.Faction)) continue;
            if (IsForeignTown(hex, unit.Faction) && !(allowEnterGoal && hex == goal)) continue;

            float d = Vector2.Distance(hex.Pos, goal.Pos);
            if (d < bestDist) { bestDist = d; bestHex = hex; }
        }

        if (bestHex != null)
            unit.PrepareMoveToHex(bestHex);
    }

    private static bool IsForeignTown(Hex hex, Faction f)
    {
        return hex.HasTown && hex.Town != null && hex.Town.Faction != f;
    }

    // Nearest enemy settlement (at war) with no defenders, within range
    private Town FindUndefendedEnemyTown(Unit unit)
    {
        float range = ENGAGE_RANGE * HexStep() + 0.01f;
        Town best = null;
        float bestDist = float.MaxValue;

        foreach (Faction f in GameManager.instance.Factions)
        {
            if (f == unit.Faction || !AtWar(unit.Faction, f)) continue;

            foreach (Town t in f.Towns)
            {
                if (t == null || t.CurHex == null) continue;
                if (t.CurHex.UnitsInHex.Exists(u => u != null && u.Faction == f)) continue; // defended

                float d = Vector2.Distance(unit.CurHex.Pos, t.CurHex.Pos);
                if (d <= range && d < bestDist) { bestDist = d; best = t; }
            }
        }
        return best;
    }

    private IEnumerator EnemyUnitMoves()
    {
        UpdateDiplomacy();

        foreach (Faction faction in GameManager.instance.Factions)
        {
            GameManager.instance.ResetAllUnits(faction);

            if (faction == GameManager.instance.PlayerFaction)
                continue;

            // copy: units can die during the loop
            foreach (Unit unit in new List<Unit>(faction.Units))
            {
                if (unit == null) continue;

                GameManager.instance.SelectAiUnit(unit);

                if (unit.Visible)
                    CameraController.instance.MoveCamera(unit.CurPos);

                if (unit.UnitStatus == UnitStatus.OnBoard)
                    continue;

                bool attackedPlayer = AutoMoveToHex(unit);

                // let the player see the combat panel before the next unit moves
                yield return new WaitForSeconds(attackedPlayer ? 4.5f : 0.1f);
            }
        }
        GameManager.instance.GameTurn++;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        GameManager.instance.StartNewTuen();
    }

    public void RandomMoveOneHex(Unit unit)
    {
        List<Hex> canGo = new List<Hex>();

        foreach (Hex hex in HexCalculator.GetHexAround(GameManager.instance.AllHexes, unit.CurHex))
        {
            if (hex.MoveCost > unit.MovePoint) continue;                                  // too expensive
            if (unit.UnitType == UnitType.Land  && hex.HexType == HexType.Ocean) continue; // land unit → no sea
            if (unit.UnitType == UnitType.Naval && hex.HexType != HexType.Ocean) continue; // ship → no land
            if (hex.UnitsInHex.Exists(u => u.Faction != unit.Faction)) continue;           // don't walk onto other factions
            if (IsForeignTown(hex, unit.Faction)) continue;                                // wanderers never walk into foreign towns

            canGo.Add(hex);
        }

        if (canGo.Count == 0) return;   // really trapped → stay this turn

        unit.PrepareMoveToHex(canGo[Random.Range(0, canGo.Count)]);
    }


    public void StartAiTurn()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        StartCoroutine(EnemyUnitMoves());
    }
}
