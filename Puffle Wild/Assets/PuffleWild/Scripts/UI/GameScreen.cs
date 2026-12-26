using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PuffleWild
{
    public class GameScreen : MonoBehaviour
    {
        [SerializeField] protected GameFlow flow;
        [SerializeField] protected TextTable texts;
        [SerializeField] Selectable firstChoice;
        [SerializeField] Button backButton;
        [SerializeField] RectTransform popIn;

        protected virtual void Awake()
        {
            if (backButton != null) backButton.onClick.AddListener(Back);
        }

        public virtual void Show()
        {
            gameObject.SetActive(true);
            if (popIn != null) StartCoroutine(Pop());
            Focus();
        }

        public virtual void Hide()
        {
            gameObject.SetActive(false);
        }

        public virtual void Back()
        {
        }

        public void Focus()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(firstChoice != null ? firstChoice.gameObject : null);
        }

        IEnumerator Pop()
        {
            float time = 0f;
            while (time < 0.25f)
            {
                popIn.localScale = Vector3.one * Tween.Bounce(time / 0.25f);
                yield return null;
                time += Time.unscaledDeltaTime;
            }
            popIn.localScale = Vector3.one;
        }
    }
}
