using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class PuffleStage : MonoBehaviour
    {
        [SerializeField] Camera view;
        [SerializeField] RawImage screen;
        [SerializeField] Transform[] feet;
        [SerializeField] RectTransform[] perches;
        [SerializeField] float puffleScale = 5f;

        RenderTexture texture;
        PuffleData[] shown;
        Puffle[] puffles;

        public void Open()
        {
            if (shown == null)
            {
                shown = new PuffleData[feet.Length];
                puffles = new Puffle[feet.Length];
            }
            Rect area = screen.rectTransform.rect;
            float scale = screen.canvas.scaleFactor;
            FreeTexture();
            texture = new RenderTexture(Mathf.Max(1, Mathf.RoundToInt(area.width * scale)), Mathf.Max(1, Mathf.RoundToInt(area.height * scale)), 24) { antiAliasing = 4 };
            view.targetTexture = texture;
            screen.texture = texture;
            gameObject.SetActive(true);
        }

        public void Close()
        {
            if (shown == null) return;
            for (int i = 0; i < feet.Length; i++) Put(i, null);
            gameObject.SetActive(false);
            FreeTexture();
        }

        public void Put(int slot, PuffleData data)
        {
            if (shown[slot] == data) return;
            if (puffles[slot] != null) Destroy(puffles[slot].gameObject);
            shown[slot] = data;
            puffles[slot] = null;
            if (data == null) return;
            Vector3 place = feet[slot].position + new Vector3(0f, 0f, -10f - slot * 4f);
            GameObject g = Instantiate(data.prefab, place, Quaternion.identity, feet[slot]);
            g.transform.localScale = Vector3.one * puffleScale;
            puffles[slot] = g.GetComponent<Puffle>();
        }

        public void Tap(int slot)
        {
            if (puffles[slot] != null) puffles[slot].Tap();
        }

        void LateUpdate()
        {
            for (int i = 0; i < feet.Length; i++) feet[i].localScale = perches[i].localScale;
        }

        void OnDestroy()
        {
            FreeTexture();
        }

        void FreeTexture()
        {
            if (texture == null) return;
            if (view != null) view.targetTexture = null;
            if (screen != null) screen.texture = null;
            texture.Release();
            Destroy(texture);
            texture = null;
        }
    }
}
