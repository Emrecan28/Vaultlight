// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using System;
using UnityEngine;
using Vaultlight.Core;

namespace Vaultlight.Player
{
    /// <summary>K4: gadget inventory (coins, EMPs). Counts go to the HUD through GameEvents.GadgetsChanged.</summary>
    public class PlayerGadgets : MonoBehaviour
    {
        [SerializeField] int _coins = 3;
        [SerializeField] int _emps = 2;

        public int Coins => _coins;
        public int Emps => _emps;
        public event Action Changed;

        void Start() => Notify();

        public void SetCounts(int coins, int emps) { _coins = Mathf.Max(0, coins); _emps = Mathf.Max(0, emps); Notify(); }
        public void AddCoins(int n) { _coins += Mathf.Max(0, n); Notify(); }

        public bool TryUseCoin()
        {
            if (_coins <= 0) return false;
            _coins--; Notify(); GameEvents.RaiseGadgetUsed("Coin");
            return true;
        }

        public bool TryUseEmp()
        {
            if (_emps <= 0) return false;
            _emps--; Notify(); GameEvents.RaiseGadgetUsed("EMP");
            return true;
        }

        void Notify()
        {
            Changed?.Invoke();
            GameEvents.RaiseGadgetsChanged(_coins, _emps);
        }
    }
}
