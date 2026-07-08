using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 游戏管理器。任一方 HP 归零时重新加载场景。
/// </summary>
public class GameManager : MonoBehaviour
{
    void Start()
    {
        // 监听所有 HealthComponent 的死亡事件
        var all = FindObjectsByType<HealthComponent>(FindObjectsSortMode.None);
        foreach (var h in all)
            h.OnDeath.AddListener(() => Restart());
    }

    void Restart()
    {
        Debug.Log("[GameManager] Restarting scene...");
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
