using System;
using System.Collections;
using System.Text;
using Scripts.Data.Actor;
using Scripts.Data.Conflict;
using Scripts.Data.Level;
using Scripts.View;
using UnityEngine;
using UnityEngine.UI;

namespace Scripts.UI
{
    public sealed class GameHud : MonoBehaviour
    {
        private static readonly Color TextColor = new Color(0.956f, 0.969f, 0.984f);

        private LevelData level;
        private ActorGraphics actorGraphics;
        private int bestStars;
        private int levelCount;
        private Action restartAction;
        private Action homeAction;

        [Header("Scene refs")]
        [SerializeField] private Text levelLabel;
        [SerializeField] private Text statsLabel;
        [SerializeField] private Text conflictLabel;
        [SerializeField] private Button restartButton;

        [Header("Message")]
        [SerializeField] private Image messagePanel;
        [SerializeField] private Text messageText;

        [Header("Panels")]
        [SerializeField] private GameObject winPanel;
        [SerializeField] private GameObject lossPanel;

        [Header("Win panel refs")]
        [SerializeField] private Text winStars;
        [SerializeField] private Text winDetails;
        [SerializeField] private Button winNextButton;
        [SerializeField] private Button winRestartButton;
        [SerializeField] private Button winHomeButton;

        [Header("Loss panel refs")]
        [SerializeField] private Text lossMessage;
        [SerializeField] private Button lossRestartButton;

        private Coroutine messageRoutine;
        private Coroutine lossRoutine;
        private Action lossRestartAction;

        public bool IsBlockingInput
        {
            get
            {
                return (winPanel != null && winPanel.activeSelf)
                    || (lossPanel != null && lossPanel.activeSelf);
            }
        }

        public void Initialize(LevelData levelData, ActorGraphics graphics, int bestStarsValue, int totalLevels, Action onRestart, Action onHome, Action onNext)
        {
            level = levelData;
            actorGraphics = graphics;
            bestStars = bestStarsValue;
            levelCount = totalLevels;
            restartAction = onRestart;
            homeAction = onHome;

            Wire(onNext);
            Refresh();
        }

        public void SetState(int crossings, int passengers, int capacity)
        {
            if (statsLabel != null)
                statsLabel.text = "Переправ: " + crossings + "    Лодка: " + passengers + "/" + capacity;
        }

        public void ShowMessage(string message, bool isError)
        {
            if (messagePanel == null || messageText == null)
                return;

            messagePanel.gameObject.SetActive(true);
            messagePanel.color = isError
                ? new Color(0.32f, 0.09f, 0.11f, 0.95f)
                : new Color(0.06f, 0.18f, 0.28f, 0.95f);
            messageText.text = message;
            messageText.color = isError ? new Color(1f, 0.82f, 0.82f) : TextColor;

            if (messageRoutine != null)
                StopCoroutine(messageRoutine);

            messageRoutine = StartCoroutine(HideMessageLater());
        }

        public void ShowWin(int stars, int crossings, int bestCrossings, bool hasNext, Action nextAction, Action restart, Action home)
        {
            if (winPanel == null || lossPanel == null)
                return;

            winPanel.SetActive(true);
            lossPanel.SetActive(false);
            lossRestartAction = null;

            if (winStars != null)
                winStars.text = StarsString(stars);
            if (winDetails != null)
                winDetails.text = "Переправ: " + crossings + "\nЛучший результат: " + bestCrossings + "\nЗвёзды: " + stars + " / 3";
            if (winNextButton != null)
                winNextButton.gameObject.SetActive(hasNext);

            ConfigureButton(winNextButton, nextAction);
            ConfigureButton(winRestartButton, restart);
            ConfigureButton(winHomeButton, home);
        }

        public void ShowLoss(string message, float restartDelay, Action restart)
        {
            if (winPanel == null || lossPanel == null)
                return;

            lossRestartAction = restart;
            lossPanel.SetActive(true);
            winPanel.SetActive(false);

            if (lossMessage != null)
            {
                lossMessage.text = string.IsNullOrEmpty(message)
                    ? "Акторы не поладили. Попробуйте другой порядок."
                    : message;
            }

            if (lossRoutine != null)
            {
                StopCoroutine(lossRoutine);
                lossRoutine = null;
            }

            lossRoutine = StartCoroutine(RestartAfterLoss(restartDelay));
        }

        public void ShowConflictLoss(ActorData first, ActorData second, float restartDelay, Action restart)
        {
            string message = ColorTag(first) + " и " + ColorTag(second) + " не могут остаться вместе.";
            ShowLoss(message, restartDelay, restart);
        }

        private void Wire(Action onNext)
        {
            ConfigureButton(restartButton, () => restartAction?.Invoke());
            ConfigureButton(winNextButton, () => onNext?.Invoke());
            ConfigureButton(winRestartButton, () => restartAction?.Invoke());
            ConfigureButton(winHomeButton, () => homeAction?.Invoke());
            ConfigureButton(lossRestartButton, RequestLossRestart);

            if (winPanel != null)
                winPanel.SetActive(false);
            if (lossPanel != null)
                lossPanel.SetActive(false);
            if (messagePanel != null)
                messagePanel.gameObject.SetActive(false);
        }

        private void Refresh()
        {
            if (levelLabel != null && level != null)
                levelLabel.text = level.LevelName + "  •  Уровень " + level.LevelNumber;

            if (conflictLabel != null && level != null)
                conflictLabel.text = BuildConflictsText(level);

            SetState(0, 0, level == null ? 1 : level.BoatCapacity);
        }

        private string BuildConflictsText(LevelData data)
        {
            if (data == null || data.Actors == null || data.Actors.Count == 0)
                return "<b>Конфликты</b>\n—";

            StringBuilder builder = new StringBuilder();
            builder.Append("<b>Конфликты</b>\n");

            ConflictMatrix conflicts = data.Conflicts;
            if (conflicts == null)
            {
                builder.Append("—");
                return builder.ToString();
            }

            int count = 0;
            int actorCount = data.Actors.Count;
            for (int i = 0; i < actorCount; i++)
            {
                for (int j = i + 1; j < actorCount; j++)
                {
                    if (!conflicts.IsIncompatible(i, j))
                        continue;

                    ActorData a = data.Actors[i];
                    ActorData b = data.Actors[j];
                    if (a == null || b == null)
                        continue;

                    if (count > 0)
                        builder.Append('\n');

                    builder.Append(ColorTag(a)).Append(" ⚔ ").Append(ColorTag(b));
                    count++;
                }
            }

            if (count == 0)
                builder.Append("Нет конфликтов");

            return builder.ToString();
        }

        private string ColorTag(ActorData actor)
        {
            if (actor == null)
                return "?";

            Color color = actorGraphics == null ? Color.white : actorGraphics.GetColor(actor.Id);
            // Preserve the material's hue while keeping names readable on a dark panel.
            Color.RGBToHSV(color, out float hue, out float saturation, out float brightness);
            color = Color.HSVToRGB(hue, saturation, Mathf.Max(brightness, 0.75f));
            string hex = ColorUtility.ToHtmlStringRGB(color);
            string name = (actor.DisplayName ?? actor.Id ?? "?").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
            return "<color=#" + hex + ">" + name + "</color>";
        }

        private void ConfigureButton(Button button, Action action)
        {
            if (button == null)
                return;

            button.onClick.RemoveAllListeners();
            if (action != null)
                button.onClick.AddListener(() => action());
        }

        private void RequestLossRestart()
        {
            Action action = lossRestartAction;
            lossRestartAction = null;

            if (lossRoutine != null)
            {
                StopCoroutine(lossRoutine);
                lossRoutine = null;
            }

            action?.Invoke();
        }

        private IEnumerator RestartAfterLoss(float delay)
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0.5f, delay));

            lossRoutine = null;
            RequestLossRestart();
        }

        private IEnumerator HideMessageLater()
        {
            yield return new WaitForSeconds(2.2f);

            if (messagePanel != null)
                messagePanel.gameObject.SetActive(false);
            messageRoutine = null;
        }

        private static string StarsString(int stars)
        {
            stars = Mathf.Clamp(stars, 0, 3);
            return new string('★', stars) + new string('☆', 3 - stars);
        }
    }
}
