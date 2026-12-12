using UnityEngine;

public class DamagePopupPresenter : MonoBehaviour
{
    [SerializeField] private DamagePopup popupPrefab;

    private Health health;

    public void Bind(Health value)
    {
        if (health == value)
            return;

        Unsubscribe();
        health = value;

        if (isActiveAndEnabled)
            Subscribe();
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void Subscribe()
    {
        if (health != null)
            health.Damaged += HandleDamaged;
    }

    private void Unsubscribe()
    {
        if (health != null)
            health.Damaged -= HandleDamaged;
    }

    private void HandleDamaged(float amount)
    {
        DamagePopup.Spawn(transform.position, amount, popupPrefab);
    }
}
