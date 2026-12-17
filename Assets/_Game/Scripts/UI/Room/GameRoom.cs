using System;
using BottleSort.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Комната на вкладке бонуса: четыре стола с мини-играми, у каждого табличка с ценой.
    public sealed class GameRoom : MonoBehaviour
    {
        [Serializable]
        public struct Station
        {
            public MiniGame game;
            public Button button;
            public TMP_Text price;
        }

        [SerializeField] Station[] stations = Array.Empty<Station>();
        [SerializeField] MiniGameOverlay overlay;

        void Awake()
        {
            foreach (var station in stations)
            {
                var game = station.game;
                station.button.onClick.AddListener(() => overlay.Open(game));
            }
        }

        void OnEnable()
        {
            foreach (var station in stations)
                if (station.price != null)
                    station.price.text = Loc.Number(MiniGames.Price(station.game));
        }
    }
}
