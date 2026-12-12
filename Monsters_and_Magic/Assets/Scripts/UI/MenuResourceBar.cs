using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MenuResourceBar : MonoBehaviour
{
    [Serializable]
    public sealed class Entry
    {
        public ResourceConfig resource;
        public Image icon;
        public TMP_Text label;

        private int displayedAmount;
        private bool hasAmount;

        public void Bind()
        {
            icon.sprite = resource.icon;
            icon.enabled = icon.sprite != null;
        }

        public void SetAmount(int amount)
        {
            if (hasAmount && displayedAmount == amount)
                return;

            displayedAmount = amount;
            hasAmount = true;
            label.text = amount.ToString();
        }
    }

    [SerializeField] private Entry[] entries;

    private void Start()
    {
        foreach (Entry entry in entries)
            entry.Bind();
        Refresh();
    }

    private void Update() => Refresh();

    private void Refresh()
    {
        ResourceWallet wallet = GameContext.Instance.Player.Resources;
        foreach (Entry entry in entries)
            entry.SetAmount(wallet.Get(entry.resource));
    }
}
