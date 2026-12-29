using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class MapScreen : GameScreen
    {
        [SerializeField] GameDatabase database;
        [SerializeField] Button homeButton;
        [SerializeField] Button previousZoneButton;
        [SerializeField] Button collectionButton;
        [SerializeField] GameObject newPuffleMark;
        [SerializeField] TMP_Text starTotal;
        [SerializeField] GameObject gateMessage;
        [SerializeField] Button gateMessageButton;
        [SerializeField] GameObject gateReady;
        [SerializeField] Button gateReadyButton;
        [SerializeField] GameObject gatePrompt;
        [SerializeField] TMP_Text gatePrice;
        [SerializeField] Button gateNoButton;
        [SerializeField] Button gateYesButton;
        [SerializeField] GameObject reward;
        [SerializeField] HandlerTalk talk;
        [SerializeField] string rewardKey;
        [SerializeField] string collectionKey;
        [SerializeField] string keepEarningKey;
        [SerializeField] string bonusKey;
        [SerializeField] string welcomeKey;
        [SerializeField] string lessonsDoneKey;
        [SerializeField] string gateReadyKey;

        int gateZone;

        public bool Talking => reward.activeSelf;

        protected override void Awake()
        {
            base.Awake();
            homeButton.onClick.AddListener(flow.OpenHome);
            previousZoneButton.onClick.AddListener(flow.OpenPreviousZone);
            collectionButton.onClick.AddListener(OpenCollection);
            gateMessageButton.onClick.AddListener(CloseGateMessage);
            gateReadyButton.onClick.AddListener(CloseGateReady);
            gateNoButton.onClick.AddListener(CloseGatePrompt);
            gateYesButton.onClick.AddListener(OpenGate);
            gatePrice.text = SaveData.ZonePrice.ToString();
        }

        public override void Show()
        {
            base.Show();
            ShowButtons(true);
            ShowTotal();
            newPuffleMark.SetActive(SaveData.NewPuffle);
            gateMessage.SetActive(false);
            gateReady.SetActive(false);
            gatePrompt.SetActive(false);
            reward.SetActive(false);
            talk.Clear();
        }

        void ShowTotal()
        {
            starTotal.text = SaveData.StarsLeft(database).ToString();
        }

        void ShowButtons(bool visible)
        {
            homeButton.gameObject.SetActive(visible && flow.Zone <= 1);
            previousZoneButton.gameObject.SetActive(visible && flow.Zone > 1);
            collectionButton.gameObject.SetActive(visible);
            starTotal.transform.parent.gameObject.SetActive(visible);
        }

        void OpenCollection()
        {
            newPuffleMark.SetActive(false);
            flow.OpenCollection(this);
        }

        public void ShowGateReady()
        {
            gateReady.SetActive(true);
            gateReadyButton.Select();
            Sounds.Play(Sound.WindowOpen);
        }

        void CloseGateReady()
        {
            gateReady.SetActive(false);
            Sounds.Play(Sound.WindowClose);
            StartCoroutine(TalkAboutGate());
        }

        IEnumerator TalkAboutGate()
        {
            reward.SetActive(true);
            ShowButtons(false);
            yield return flow.LookAtGate();
            yield return Say(gateReadyKey, HandlerPose.Pointing);
            ShowButtons(true);
            StopTalking();
        }

        public void ShowGatePrompt(int zone)
        {
            gateZone = zone;
            StartCoroutine(AskGate());
        }

        IEnumerator AskGate()
        {
            reward.SetActive(true);
            yield return flow.LookAtGate();
            reward.SetActive(false);
            gatePrompt.SetActive(true);
            gateYesButton.Select();
            Sounds.Play(Sound.WindowOpen);
        }

        void CloseGatePrompt()
        {
            gatePrompt.SetActive(false);
            Sounds.Play(Sound.WindowClose);
            flow.FreeMap();
            Focus();
        }

        void OpenGate()
        {
            flow.OpenGate(gateZone);
            ShowTotal();
            CloseGatePrompt();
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

        public void ShowPuffleFound(bool last)
        {
            StartCoroutine(TalkAboutPuffle(last));
        }

        IEnumerator TalkAboutPuffle(bool last)
        {
            reward.SetActive(true);
            ShowButtons(false);
            yield return Say(rewardKey, HandlerPose.Pointing);
            yield return Say(collectionKey, HandlerPose.Pointing);
            if (last) yield return Say(keepEarningKey, HandlerPose.Pointing);
            ShowButtons(true);
            StopTalking();
        }

        public void ShowBonusHint()
        {
            StartCoroutine(Message(bonusKey));
        }

        public void ShowLessonsDone()
        {
            StartCoroutine(Message(lessonsDoneKey));
        }

        public void ShowWelcome()
        {
            StartCoroutine(Welcome());
        }

        IEnumerator Welcome()
        {
            yield return Message(welcomeKey);
            flow.StartFirstLevel();
        }

        IEnumerator Message(string key)
        {
            reward.SetActive(true);
            yield return Say(key, HandlerPose.Puffles);
            StopTalking();
        }

        void StopTalking()
        {
            reward.SetActive(false);
            flow.FreeMap();
            Focus();
        }

        IEnumerator Say(string key, HandlerPose pose)
        {
            talk.Open(pose, texts.Get(key), true);
            while (talk.IsShowing) yield return null;
        }

        public override void Back()
        {
            if (talk.IsOpen) talk.Close();
            else if (reward.activeSelf) return;
            else if (gateMessage.activeSelf) CloseGateMessage();
            else if (gateReady.activeSelf) CloseGateReady();
            else if (gatePrompt.activeSelf) CloseGatePrompt();
            else if (flow.Zone > 1) flow.OpenPreviousZone();
            else flow.OpenHome();
        }
    }
}
