using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD for one LaunchableEntity.
/// Shows:
/// - Damage percent
/// - HP (if used)
/// - Mass
/// - Last hitter
/// - Last hit strength
/// </summary>
public class CombatHud : MonoBehaviour
{
    [Header("Target")]
    public LaunchableEntity target;

    [Header("UI References")]
    public Slider damageSlider;      // 0..1 mapped from damagePercent01
    public Text damageText;          // "123%"
    public Text healthText;          // "83 / 100"
    public Text massText;            // "Mass: 1.23"
    public Text lastHitterText;      // "Last hit by: Enemy"
    public Text lastHitStrengthText; // "Last hit: 15.4"

    [Header("Formatting")]
    public string damageFormat = "0";      // integer percent, e.g., 123
    public string massFormat = "0.00";     // mass display
    public string hitStrengthFormat = "0.0";

    private void Update()
    {
        if (target == null)
        {
            SetSafe("--", "--", "--", "None", "--", 0f);
            return;
        }

        // Damage
        float dmgPercent = target.damagePercent;
        float dmg01 = target.damagePercent01;
        string dmgString = dmgPercent.ToString(damageFormat) + "%";

        // Health (optional)
        string hpString = "";
        if (target.useHealth)
        {
            hpString = Mathf.RoundToInt(target.currentHealth) + " / " +
                       Mathf.RoundToInt(target.maxHealth);
        }
        else
        {
            hpString = "HP: n/a";
        }

        // Mass
        float mass = target.Rigidbody != null ? target.Rigidbody.mass : 0f;
        string massString = "Mass: " + mass.ToString(massFormat);

        // Last hitter
        string lastHitterName = target.lastHitter != null ? target.lastHitter.name : "None";

        // Last hit strength
        string lastHitString = target.lastHitStrength.ToString(hitStrengthFormat);

        // Apply to UI
        SetSafe(dmgString, hpString, massString, lastHitterName, lastHitString, dmg01);
    }

    private void SetSafe(
        string dmg,
        string hp,
        string mass,
        string lastHitter,
        string lastHitStrength,
        float dmg01)
    {
        if (damageText != null) damageText.text = dmg;
        if (healthText != null) healthText.text = hp;
        if (massText != null) massText.text = mass;

        if (lastHitterText != null)
            lastHitterText.text = "Last hit by: " + lastHitter;

        if (lastHitStrengthText != null)
            lastHitStrengthText.text = "Last hit: " + lastHitStrength;

        if (damageSlider != null)
            damageSlider.value = dmg01;
    }
}
