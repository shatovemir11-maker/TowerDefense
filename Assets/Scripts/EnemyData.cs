using UnityEngine;

[CreateAssetMenu(fileName = "NewEnemyData", menuName = "Tower Defense/Enemy Data")]
public class EnemyData : ScriptableObject
{
    public string enemyName = "Враг";
    public Sprite sprite;
    public float speed = 3f;
    public int health = 100;
    public int goldReward = 10;
    public Color color = Color.white;
    public float scale = 1f;

    [Header("Прогрессия")]
    public int minLevel = 1;
    public float weight = 1f;
}