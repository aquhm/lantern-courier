using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using LanternCourier.Core;
using LanternCourier.Enemy;
using LanternCourier.Player;
using LanternCourier.Quest;
using LanternCourier.World;
using R3;
using TMPro;
using UnityEngine;

namespace LanternCourier.UI
{
    // Dev readout for night runs. Not placed in any scene; drop it on a canvas while testing.
    public sealed class CourierDebugOverlay : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] TMP_Text toast;
        [SerializeField] LanternFuel fuel;
        [SerializeField] QuestBoard board;
        [SerializeField] MothSpawner spawner;
        [SerializeField] DayNightCycle cycle;
        [SerializeField] float toastSeconds = 2f;

        int coins;
        float fuelRatio;
        string lastEvent = string.Empty;

        void Start()
        {
            GameSession.Instance.Wallet.Coins
                .Subscribe(value => coins = value);
            GameSession.Instance.FuelRatio.Subscribe(value => fuelRatio = value).AddTo(this);
            board.OrderCompleted += OnOrderCompleted;
            toast.text = string.Empty;
        }

        void OnDestroy()
        {
            if (board != null)
            {
                board.OrderCompleted -= OnOrderCompleted;
            }
        }

        void OnOrderCompleted(DeliveryOrder order)
        {
            lastEvent = $"delivered #{order.Id}";
            ShowToast(lastEvent).Forget();
        }

        public async void FlashWarning(string text)
        {
            toast.color = Color.red;
            await ShowToast(text);
            toast.color = Color.white;
        }

        public void ClearToastLater()
        {
            UniTask.Delay(TimeSpan.FromSeconds(toastSeconds))
                .ContinueWith(() => toast.text = string.Empty);
        }

        async UniTask ShowToast(string text)
        {
            toast.text = text;
            await UniTask.Delay(TimeSpan.FromSeconds(toastSeconds), cancellationToken: this.GetCancellationTokenOnDestroy());
            toast.text = string.Empty;
        }

        void Update()
        {
            var lines = new List<string>();
            lines.Add("Hour " + cycle.Hour.ToString("00.0"));
            lines.Add(cycle.IsNight ? "Night" : "Day");
            lines.Add($"Fuel {fuel.Current:0.0}/{fuel.Capacity:0.0}");
            lines.Add($"Fuel ratio {fuelRatio:P0}");
            lines.Add("Coins " + coins);
            lines.Add($"Wave {spawner.Wave}, alive {spawner.Alive}");

            var destinations = board.Available
                .Where(o => o.Reward > 0)
                .OrderByDescending(o => o.Reward)
                .Select(o => o.Destination)
                .ToArray();
            lines.Add("Board: " + string.Join(", ", destinations));

            int total = board.Available.Sum(o => o.Reward);
            lines.Add("Board total " + total + "c");

            if (board.Active != null)
            {
                lines.Add($"Active #{board.Active.Id} to {board.Active.Destination}");
            }

            if (lastEvent.Length > 0)
            {
                lines.Add("Last " + lastEvent);
            }

            label.text = string.Join("\n", lines);
        }

        void LateUpdate()
        {
            if (fuel.IsEmpty)
            {
                toast.text = "Lantern empty at " + cycle.Hour.ToString("00.0");
            }
        }
    }
}
