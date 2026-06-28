using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerStatsUI : MonoBehaviour
{
    [SerializeField] private Image healthBar;

    private void Update()
    {
        UpdateStatsTextMesh();
    }

    private void UpdateStatsTextMesh()
    {
        // 0 to 1
        healthBar.fillAmount = Player.Instance.GetHealthNormalized();
        
    }
}
