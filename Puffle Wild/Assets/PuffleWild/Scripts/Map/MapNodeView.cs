using System.Collections;
using TMPro;
using UnityEngine;

namespace PuffleWild
{
    public class MapNodeView : MonoBehaviour
    {
        const float FirstStar = 1f;
        const float NextStar = 0.25f;
        const float StarTime = 1f;
        const float UnlockWait = 0.5f;
        const float UnlockFade = 1.25f;
        const float UnlockSpeed = 2f;

        [SerializeField] SpriteRenderer disc;
        [SerializeField] SpriteRenderer[] stars;
        [SerializeField] TMP_Text number;
        [SerializeField] TMP_Text numberShadow;
        [SerializeField] Transform puffleSpot;
        [SerializeField] GameObject starEffect;
        [SerializeField] GameObject unlockEffect;
        [SerializeField] GameDatabase database;
        [SerializeField] Sprite open;
        [SerializeField] Sprite complete;
        [SerializeField] Sprite bonus;
        [SerializeField] Sprite gate;
        [SerializeField] Sprite locked;
        [SerializeField] Sprite bonusFar;
        [SerializeField] Sprite bonusLocked;
        [SerializeField] Sprite gateFar;
        [SerializeField] Sprite gateLocked;
        [SerializeField] SpriteRenderer padlock;
        [SerializeField] Sprite farPadlock;
        [SerializeField] Sprite nearPadlock;
        [SerializeField] GameObject bonusGlow;

        MapNodeData data;

        public LevelData Level => data.level;

        Puffle puffle;

        public void Setup(MapNodeData node, int index)
        {
            data = node;
            name = node.kind == MapNodeKind.Level && node.level != null ? "Level " + node.level.Key : node.kind + " " + index;
            disc.transform.localRotation = Quaternion.Euler(0f, 0f, node.rotation * Mathf.Rad2Deg);
            if (node.level == null || !node.level.bonus) return;
            PuffleData p = database.Puffle(node.level.givesPuffle);
            if (p == null) return;
            puffleSpot.localRotation = Quaternion.Euler(-MapWalker.Tilt, 0f, 0f);
            puffle = Instantiate(p.prefab, puffleSpot).GetComponent<Puffle>();
        }

        public bool TapPuffle(Vector2 world)
        {
            if (puffle == null) return false;
            foreach (Renderer r in puffle.GetComponentsInChildren<Renderer>())
            {
                Bounds b = r.bounds;
                if (world.x < b.min.x || world.x > b.max.x || world.y < b.min.y || world.y > b.max.y) continue;
                puffle.Tap();
                return true;
            }
            return false;
        }

        public void Refresh(bool reached, bool unlocked)
        {
            int won = data.level == null ? 0 : SaveData.Stars(data.level);
            bool special = data.level != null && data.level.bonus;
            if (data.kind == MapNodeKind.Portal) disc.sprite = unlocked ? gate : reached ? gateLocked : gateFar;
            else if (!unlocked) disc.sprite = !special ? locked : reached ? bonusLocked : bonusFar;
            else if (special) disc.sprite = bonus;
            else disc.sprite = won > 0 ? complete : open;
            padlock.gameObject.SetActive(data.kind == MapNodeKind.Portal && !unlocked);
            padlock.sprite = reached ? nearPadlock : farPadlock;
            for (int i = 0; i < stars.Length; i++) stars[i].gameObject.SetActive(i < won);
            bonusGlow.SetActive(unlocked && special && won == 0);
            bool counts = unlocked && !special && data.level != null;
            number.gameObject.SetActive(counts);
            numberShadow.gameObject.SetActive(counts);
            if (counts) number.text = numberShadow.text = data.level.number.ToString();
        }

        public void CelebrateStars(int newStars)
        {
            StartCoroutine(ShowNewStars(SaveData.Stars(data.level), newStars));
        }

        public static float StarsTime(int newStars)
        {
            return newStars > 0 ? FirstStar + NextStar * newStars : 0f;
        }

        public void CelebrateUnlock(float delay)
        {
            Refresh(true, false);
            StartCoroutine(Unlock(delay + UnlockWait));
        }

        IEnumerator Unlock(float delay)
        {
            yield return new WaitForSeconds(delay);
            GameObject g = Instantiate(unlockEffect, transform.position + Vector3.back, Quaternion.identity, transform);
            g.GetComponent<ClipPlayer>().Speed = UnlockSpeed;
            Sounds.Play(Sound.LevelUnlocked);
            yield return Tween.Run(UnlockFade * 0.5f, k => SetAlpha(1f - k));
            Refresh(true, true);
            yield return Tween.Run(UnlockFade * 0.5f, SetAlpha);
        }

        void SetAlpha(float alpha)
        {
            disc.color = new Color(1f, 1f, 1f, alpha);
            padlock.color = disc.color;
            number.alpha = numberShadow.alpha = alpha;
        }

        IEnumerator ShowNewStars(int total, int newStars)
        {
            int first = Mathf.Max(0, total - newStars);
            for (int i = first; i < total; i++) stars[i].gameObject.SetActive(false);
            yield return new WaitForSeconds(FirstStar);
            for (int i = first; i < total; i++)
            {
                StartCoroutine(PopStar(stars[i]));
                yield return new WaitForSeconds(NextStar);
            }
        }

        IEnumerator PopStar(SpriteRenderer star)
        {
            Transform t = star.transform;
            GameObject g = Instantiate(starEffect, t.position + Vector3.back, t.rotation, transform);
            Sounds.Play(Sound.MapStar);
            yield return new WaitForSeconds(StarTime);
            star.gameObject.SetActive(true);
            Destroy(g);
        }
    }
}
