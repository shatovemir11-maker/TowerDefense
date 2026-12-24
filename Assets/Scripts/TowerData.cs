using UnityEngine;

[CreateAssetMenu(fileName = "NewTowerData", menuName = "Tower Defense/Tower Data")]
public class TowerData : ScriptableObject
{
    public string towerName = "Башня";
    public Sprite sprite;
    public int cost = 50;
    public float range = 5f;
    public float fireRate = 2f;
    public int damage = 25;
    public Color towerColor = Color.cyan;

    [Header("Улучшение")]
    public int upgradeCost = 40;
    public int damageBonus = 15;
    public float rangeBonus = 0.5f;
    public float fireRateBonus = 0.4f;
}