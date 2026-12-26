using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class MapScreen : GameScreen
    {
        const float RewardDelay = 1f;
        const float RewardRise = 0.57f;
        const float RewardHold = 1.5f;
        const float RewardFade = 0.5f;

        [SerializeField] GameDatabase database;
        [SerializeField] Camera view;
        [SerializeField] Button homeButton;
        [SerializeField] Button collectionButton;
        [SerializeField] TMP_Text starTotal;
        [SerializeField] GameObject gateMessage;
        [SerializeField] Button gateMessageButton;
        [SerializeField] GameObject reward;
        [SerializeField] Image rewardPortrait;
        [SerializeField] GameObject rewardSparkle;
        [SerializeField] HandlerTalk talk;
        [SerializeField] string rewardKey;
        [SerializeField] string collectionKey;
        [SerializeField] string bonusKey;

        protected override void Awake()
        {
            base.Awake();
            homeButton.onClick.AddListener(flow.OpenHome);
            collectionButton.onClick.AddListener(() => flow.OpenCollection(this));
            gateMessageButton.onClick.AddListener(CloseGateMessage);
        }

        public override void Show()
        {
            base.Show();
            starTotal.text = SaveData.TotalStars(database).ToString();
            gateMessage.SetActive(false);
            reward.SetActive(false);
            talk.Clear();
        }

        public void ShowGateMessage()
        {
            gateMessage.SetActive(true);
            gateMessageButton.Select();
            Sounds.Play(Sound.WindowOpen);
        }

        void CloseGateMessage()
        {
            gateMessage.SetActive(false);
            Sounds.Play(Sound.WindowClose);
            flow.FreeMap();
            Focus();
        }

        public void ShowReward(PuffleData puffle)
        {
            StartCoroutine(Reward(puffle));
        }

        public void ShowBonusHint()
        {
            StartCoroutine(BonusHint());
        }

        IEnumerator Reward(PuffleData puffle)
        {
            reward.SetActive(true);
            rewardPortrait.sprite = puffle.portrait;
            SetPortrait(-200f, 0f);
            yield return new WaitForSeconds(RewardDelay);
            GameObject g = Instantiate(rewardSparkle, view.transform.position + Vector3.forward * 5f, rewardSparkle.transform.rotation);
            g.transform.localScale *= 3f;
            Sounds.Play(Sound.PuffleWon);
            Sounds.Play(Sound.Congratulations);
            yield return Tween.Run(RewardRise, k => SetPortrait(-200f * (1f - k), k));
            yield return new WaitForSeconds(RewardHold);
            yield return Tween.Run(RewardFade, k => SetPortrait(0f, 1f - k));
            rewardPortrait.gameObject.SetActive(false);
            yield return Say(rewardKey);
            yield return Say(collectionKey);
            rewardPortrait.gameObject.SetActive(true);
            reward.SetActive(false);
            flow.FreeMap();
            Focus();
        }

        IEnumerator BonusHint()
        {
            reward.SetActive(true);
            rewardPortrait.gameObject.SetActive(false);
            yield return Say(bonusKey);
            rewardPortrait.gameObject.SetActive(true);
            reward.SetActive(false);
            flow.FreeMap();
            Focus();
        }

        void SetPortrait(float y, float alpha)
        {
            rewardPortrait.rectTransform.anchoredPosition = new Vector2(0f, y);
            rewardPortrait.color = new Color(1f, 1f, 1f, alpha);
        }

        IEnumerator Say(string key)
        {
            talk.Open(HandlerPose.Puffles, texts.Get(key), true);
            while (talk.IsShowing) yield return null;
        }

        public override void Back()
        {
            if (talk.IsOpen) talk.Close();
            else if (reward.activeSelf) return;
            else if (gateMessage.activeSelf) CloseGateMessage();
            else flow.OpenHome();
        }
    }
}
