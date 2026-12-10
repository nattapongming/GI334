using UnityEngine;
using UnityEngine.EventSystems;

public class Town : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] protected Faction faction;
    public Faction Faction { get { return faction; } }

    [SerializeField] protected int visualRange;
    public int VisualRange { get { return visualRange; } }

    [SerializeField] private Vector2 curPos;
    public Vector2 CurPos { get { return curPos; } set { curPos = value; } }

    [SerializeField] protected Hex curHex;
    public Hex CurHex { get { return curHex; } set { curHex = value; } }

    [Header("Town")]
    [SerializeField] protected SpriteRenderer townSprite;
    public SpriteRenderer TownSprite { get { return townSprite; } }

    [Header("Border")]
    [SerializeField] protected SpriteRenderer borderSprite;

    [Header("Flag")]
    [SerializeField] protected SpriteRenderer flagSprite;

    [SerializeField] protected GameManager gameMgr;

    // Product

    [SerializeField] private int[] warehouse = new int [16];
    public int[] Warehouse { get { return warehouse; } }

    [SerializeField] private int[] totalYieldThisTurn = new int [16]; // Production this turn
    public int[] TotalYieldThisTurn { get { return totalYieldThisTurn; } set { totalYieldThisTurn = value; } }

    [SerializeField] private int crossNum; // no, of crosses produced in this turn
    public int CrossNum { get { return crossNum; } set { crossNum = value; } }
    [SerializeField] private int bellNum; // no, of bells produced in this turn
    public int BellNum { get { return bellNum; } set { bellNum = value; } }
    public void TownInit(GameManager gameMgr, Faction fact)
    {
        this.gameMgr = gameMgr;
        faction = fact;
        flagSprite.sprite = fact.FlagIcon;
        townSprite.sprite = fact.TownIcon;
    }

    // Captured: the colony now belongs to another faction
    public void ChangeOwner(Faction newOwner)
    {
        faction = newOwner;
        flagSprite.sprite = newOwner.FlagIcon;
        townSprite.sprite = newOwner.TownIcon;
    }

    public void AccumulateToWarehouse()
    {
        for (int i = 0; i < 16; i++)
        {
            warehouse[i] += totalYieldThisTurn[i];
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            if (faction == gameMgr.PlayerFaction)
                gameMgr.SetupCurrentTown(this);
        }

        if (eventData.button == PointerEventData.InputButton.Right)
            PlayerRightClick();
    }

    // Right-click with the selected unit next to this town: move in, attack the defenders, or occupy it
    public void PlayerRightClick()
    {
        Unit unit = gameMgr.CurUnit;
        if (unit == null || unit.CurHex == null) return;
        if (!gameMgr.CheckIfHexIsAdjacent(unit.CurHex, curHex)) return;

        if (faction == unit.Faction) // our own town
        {
            unit.PrepareMoveToHex(curHex);
            return;
        }

        // Enemy town: the town's own defenders must be beaten first
        Unit defender = curHex.UnitsInHex.Find(u => u != null && u.Faction == faction);
        if (defender != null)
        {
            if (faction.AtPeaceWithPlayer) gameMgr.ToAttackNationAtPeace(defender);
            else unit.AttackUnit(curHex, defender);
            return;
        }

        // Another nation's troops are already occupying this settlement: don't fight them by mistake
        Unit third = curHex.UnitsInHex.Find(u => u != null && u.Faction != faction && u.Faction != unit.Faction);
        if (third != null)
        {
            if (!third.Faction.AtPeaceWithPlayer)
            {
                unit.AttackUnit(curHex, third); // we're at war with them anyway
            }
            else
            {
                gameMgr.CurTarget = null;
                DialogManager.instance.ShowArmyNotice(
                    $"The {AiManager.NationName(third.Faction.Nation)} are already occupying this settlement.");
            }
            return;
        }

        // Undefended: at war -> walk in and start occupying; at peace -> ask to declare war first
        if (faction.AtPeaceWithPlayer) gameMgr.ToDeclareWarOnTownOwner(faction);
        else unit.PrepareMoveToHex(curHex);
    }
}