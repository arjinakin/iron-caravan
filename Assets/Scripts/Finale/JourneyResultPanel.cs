using System;
using System.Globalization;
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Sefer sonu ekranı: solda yıldızlar ve kazanç, sağda ilk sıradakiler ve oyuncu.</summary>
public class JourneyResultPanel : MonoBehaviour
{
    [Serializable]
    struct RowTexts
    {
        public Text rank, name, money;

        public void Show(int place, LeaderboardRow row)
        {
            rank.text = Grouped(place);
            name.text = row.Name;
            money.text = "$" + row.Money;
        }
    }

    static readonly NumberFormatInfo Dots = new NumberFormatInfo { NumberGroupSeparator = "." };

    [SerializeField] Image[] stars;
    [SerializeField] Color earnedColor = new Color(1f, 0.8f, 0.15f);
    [SerializeField] Color missedColor = new Color(0.35f, 0.3f, 0.25f);
    [SerializeField] Text faresText, goodsText, canyonText, earnedText;
    [SerializeField] RowTexts[] topRows;
    [SerializeField] RowTexts playerRow;
    [SerializeField] Text countText;
    [SerializeField] Button continueButton;

    public Button.ButtonClickedEvent Continued => continueButton.onClick;

    public void Show(JourneyState state, int starCount, Leaderboard board)
    {
        for (int i = 0; i < stars.Length; i++) stars[i].color = i < starCount ? earnedColor : missedColor;
        faresText.text = Signed(state.Fares);
        goodsText.text = Signed(state.GoodsProfit);
        canyonText.text = Signed(state.CanyonReward);
        earnedText.text = Signed(state.Earned);

        for (int i = 0; i < topRows.Length; i++) topRows[i].Show(i + 1, board[i]);
        playerRow.Show(board.PlayerRank, board.Player);
        countText.text = Grouped(board.Count) + " kişi arasında " + Grouped(board.PlayerRank) + ". sıradasın.";
        gameObject.SetActive(true);
        GameAudio.Play(GameSound.Yildiz);
    }

    static string Signed(int money) => (money < 0 ? "-$" : "+$") + Math.Abs(money);

    static string Grouped(int value) => value.ToString("#,0", Dots);
}
