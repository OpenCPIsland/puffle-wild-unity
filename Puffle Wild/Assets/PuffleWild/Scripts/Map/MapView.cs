using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PuffleWild
{
    public class MapView : MonoBehaviour
    {
        const float Unit = 0.01f;
        const float ViewSize = 3.84f;
        const float WalkSpeed = 2.048f;
        const int JumpLevels = 2;
        const float JumpPan = 0.4f;
        const float WordsWidth = 7.68f;
        const float WordsPop = 0.45f;
        const float WordsSmall = 0.2f;
        const float WordsAbove = 1.6f;
        const float WordsShine = 0.41f;
        const float WordsHold = 1.12f;
        const float WordsLeave = 1.65f;
        const float WordsRise = 1.68f;
        const float ShineSize = 3f;
        const int WordsOrder = 39;

        [SerializeField] GameDatabase database;
        [SerializeField] Camera view;
        [SerializeField] Transform root;
        [SerializeField] MapNodeView nodePrefab;
        [SerializeField] MapWalker penguin;
        [SerializeField] InputActionAsset actions;
        [SerializeField] Sprite congratulations;
        [SerializeField] GameObject textSparkle;

        readonly List<MapNodeView> nodes = new List<MapNodeView>();
        readonly List<KeyValuePair<MapSound, AudioSource>> around = new List<KeyValuePair<MapSound, AudioSource>>();
        MapData map;
        int current;
        bool walking;
        bool dragging;
        bool looking;
        bool pressed;
        bool stickCentered = true;
        Vector3 pressWorld;
        Vector2 pressScreen;
        Vector2 speed;
        InputAction move;
        InputAction confirm;

        public bool Interactive { get; set; }
        public int Zone => map == null ? 1 : map.zone;

        public event Action<LevelData> LevelChosen;
        public event Action<int> ZoneChosen;
        public event Action GateClosed;
        public event Action<int> GateReady;

        void Awake()
        {
            InputActionMap m = actions.FindActionMap("Map", true);
            move = m.FindAction("Move", true);
            confirm = m.FindAction("Confirm", true);
        }

        void OnEnable()
        {
            actions.FindActionMap("Map").Enable();
        }

        void OnDisable()
        {
            actions.FindActionMap("Map").Disable();
            walking = false;
            StopAllCoroutines();
        }

        Vector3 WorldOf(Vector2 p, float z)
        {
            return root.position + new Vector3(p.x * Unit, -p.y * Unit, z);
        }

        public void Show(MapData data)
        {
            map = data;
            foreach (Transform t in root) Destroy(t.gameObject);
            nodes.Clear();
            foreach (MapPicture p in data.pictures)
            {
                GameObject g = new GameObject(p.sprite.name);
                g.transform.SetParent(root, false);
                Vector2 middle = p.position + p.size * 0.5f;
                g.transform.position = WorldOf(middle, p.inFront ? -8f : 5f);
                SpriteRenderer r = g.AddComponent<SpriteRenderer>();
                r.sprite = p.sprite;
                r.sortingOrder = p.inFront ? 20 : -20;
                Vector2 size = p.sprite.bounds.size;
                g.transform.localScale = new Vector3(p.size.x * Unit / size.x, p.size.y * Unit / size.y, 1f);
            }
            foreach (MapGlow s in data.glows)
            {
                GameObject g = new GameObject("Glow");
                g.transform.SetParent(root, false);
                g.transform.position = WorldOf(s.position, -2f);
                SpriteRenderer r = g.AddComponent<SpriteRenderer>();
                r.sprite = data.glow;
                r.sortingOrder = 21;
                g.AddComponent<GlowFlicker>().Setup(s.scale);
            }
            around.Clear();
            foreach (MapSound s in data.sounds)
            {
                if (s.clip == null) continue;
                AudioSource a = new GameObject(s.clip.name).AddComponent<AudioSource>();
                a.transform.SetParent(root, false);
                a.playOnAwake = false;
                a.clip = s.clip;
                a.loop = true;
                a.volume = 0f;
                Sounds.Boost(a);
                around.Add(new KeyValuePair<MapSound, AudioSource>(s, a));
            }
            for (int i = 0; i < data.nodes.Length; i++)
            {
                MapNodeView n = Instantiate(nodePrefab, WorldOf(data.nodes[i].position, 0f), Quaternion.identity, root);
                n.Setup(data.nodes[i], i);
                nodes.Add(n);
            }
            Refresh();
            string last = SaveData.LastLevel(data.zone);
            current = 0;
            for (int i = 0; i < data.nodes.Length; i++)
                if (data.nodes[i].level != null && (data.nodes[i].level.Key == last && Unlocked(i) || current == 0 && data.nodes[i].level.number == 1 && !data.nodes[i].level.bonus)) current = i;
            Place();
        }

        void Place()
        {
            Vector3 p = nodes[current].transform.position;
            penguin.Place(p + new Vector3(0f, 0f, -3f));
            looking = false;
            speed = Vector2.zero;
            CenterOn(p);
        }

        public void Refresh()
        {
            for (int i = 0; i < nodes.Count; i++) nodes[i].Refresh(Reached(i), Unlocked(i));
        }

        bool ComesBack(MapNodeData n) => n.kind == MapNodeKind.Portal && n.leadsToZone < map.zone;

        bool Completed(int i)
        {
            MapNodeData n = map.nodes[i];
            return ComesBack(n) || n.level != null && SaveData.Stars(n.level) > 0;
        }

        bool Reached(int i)
        {
            MapNodeData n = map.nodes[i];
            if (Completed(i) || n.level != null && n.level.zone == 1 && n.level.number == 1 && !n.level.bonus) return true;
            for (int k = 0; k < map.nodes.Length; k++)
                if (Completed(k) && (Array.IndexOf(map.nodes[k].links, i) >= 0 || Array.IndexOf(n.links, k) >= 0)) return true;
            return false;
        }

        bool Unlocked(int i)
        {
            MapNodeData n = map.nodes[i];
            return Reached(i) && (n.kind != MapNodeKind.Portal || ComesBack(n) || SaveData.ZoneOpen(n.leadsToZone));
        }

        bool CanOpen(int i)
        {
            return map.nodes[i].kind == MapNodeKind.Portal && Reached(i) && !Unlocked(i) && SaveData.StarsLeft(database) >= SaveData.ZonePrice;
        }

        public bool HasGateToOpen
        {
            get
            {
                for (int i = 0; i < nodes.Count; i++) if (CanOpen(i)) return true;
                return false;
            }
        }

        int GateTo(int zone) => Array.FindIndex(map.nodes, n => n.kind == MapNodeKind.Portal && n.leadsToZone == zone);

        public IEnumerator LookAtGate()
        {
            int gate = Array.FindIndex(map.nodes, n => n.kind == MapNodeKind.Portal && !ComesBack(n));
            if (gate < 0) yield break;
            looking = true;
            speed = Vector2.zero;
            Vector3 to = nodes[gate].transform.position, eye = view.transform.position, end = Clamp(new Vector3(to.x, to.y, -30f));
            yield return Tween.Run(JumpPan, k => view.transform.position = Vector3.Lerp(eye, end, Tween.EaseInOut(k)));
        }

        public void OpenGate(int zone)
        {
            nodes[GateTo(zone)].CelebrateUnlock(0f, () => true);
        }

        bool Refuse(int i)
        {
            if (Unlocked(i)) return false;
            if (CanOpen(i))
            {
                GateReady?.Invoke(map.nodes[i].leadsToZone);
                return true;
            }
            Sounds.Play(Sound.LevelLocked);
            nodes[i].Refuse();
            if (map.nodes[i].kind == MapNodeKind.Portal && Reached(i)) GateClosed?.Invoke();
            return true;
        }

        void CenterOn(Vector3 p)
        {
            view.transform.position = Clamp(new Vector3(p.x, p.y, -30f));
        }

        Vector3 Clamp(Vector3 p)
        {
            float width = map.size.x * Unit, height = map.size.y * Unit;
            view.orthographicSize = Mathf.Min(ViewSize, width * 0.5f / view.aspect);
            float h = view.orthographicSize, w = h * view.aspect;
            float left = root.position.x + w, right = root.position.x + width - w;
            float top = root.position.y - h, bottom = root.position.y - height + h;
            p.x = left > right ? root.position.x + width * 0.5f : Mathf.Clamp(p.x, left, right);
            p.y = bottom > top ? root.position.y - height * 0.5f : Mathf.Clamp(p.y, bottom, top);
            return p;
        }

        void Update()
        {
            if (map == null) return;
            view.transform.position = Clamp(view.transform.position);
            Listen();
            if (!Interactive) return;
            Drag();
            if (!pressed && speed.sqrMagnitude > 0.0001f)
            {
                view.transform.position = Clamp(view.transform.position + (Vector3)speed * Time.deltaTime);
                speed = Vector2.Lerp(speed, Vector2.zero, Time.deltaTime * 4f);
            }
            Steer();
        }

        float VolumeInView(MapSound s)
        {
            Vector3 closest = Clamp(WorldOf(s.source, 0f));
            float h = view.orthographicSize, w = h * view.aspect;
            float x = (view.transform.position.x - closest.x) / w, y = (view.transform.position.y - closest.y) / h;
            float near = Mathf.Clamp01(1f - x * x - y * y);
            return s.volume * near * near;
        }

        void Listen()
        {
            Vector3 at = (penguin.transform.position - root.position) / Unit;
            Vector2 p = new Vector2(at.x, -at.y);
            bool wood = false;
            foreach (MapSound s in map.sounds) wood |= s.footsteps && s.Contains(p);
            penguin.OnWood = wood;
            Vector3 seen = view.WorldToViewportPoint(penguin.transform.position);
            bool hearPenguin = !looking || seen.x >= 0f && seen.x <= 1f && seen.y >= 0f && seen.y <= 1f;
            foreach (KeyValuePair<MapSound, AudioSource> pair in around)
            {
                float target = hearPenguin ? pair.Key.VolumeAt(p) : 0f;
                if (looking) target = Mathf.Max(target, VolumeInView(pair.Key));
                float volume = SaveData.SoundOn ? Mathf.MoveTowards(pair.Value.volume, target, Time.deltaTime * 2f) : 0f;
                pair.Value.volume = volume;
                if (volume > 0f && !pair.Value.isPlaying) pair.Value.Play();
                else if (volume <= 0f && pair.Value.isPlaying) pair.Value.Stop();
            }
        }

        void Drag()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null) return;
            Vector2 screen = pointer.position.ReadValue();
            Vector3 world = view.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
            if (pointer.press.wasPressedThisFrame && !(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                pressed = true;
                dragging = false;
                pressWorld = world;
                pressScreen = screen;
                speed = Vector2.zero;
            }
            if (!pressed) return;
            if (!dragging && (screen - pressScreen).magnitude > Screen.height * 0.02f) dragging = true;
            if (dragging)
            {
                looking = true;
                Vector3 before = view.transform.position;
                view.transform.position = Clamp(before + pressWorld - world);
                Vector2 now = (view.transform.position - before) / Mathf.Max(Time.deltaTime, 0.001f);
                speed = Vector2.Lerp(speed, now, 0.4f);
            }
            if (pointer.press.isPressed) return;
            pressed = false;
            if (dragging) return;
            int best = nodes.FindIndex(n => n.Covers(world));
            if (best >= 0)
            {
                GoTo(best);
                return;
            }
            foreach (MapNodeView n in nodes) if (n.TapPuffle(world)) return;
            float near = 0.5f;
            for (int i = 0; i < nodes.Count; i++)
            {
                float d = Vector2.Distance(nodes[i].transform.position, world);
                if (d < near)
                {
                    near = d;
                    best = i;
                }
            }
            if (best >= 0) GoTo(best);
        }

        void Steer()
        {
            if (walking) return;
            if (confirm.WasPressedThisFrame())
            {
                Choose();
                return;
            }
            Vector2 v = move.ReadValue<Vector2>();
            if (v.magnitude < 0.5f)
            {
                stickCentered = true;
                return;
            }
            if (!stickCentered) return;
            stickCentered = false;
            int best = -1;
            float score = 0.35f;
            foreach (int i in map.nodes[current].links)
            {
                Vector2 d = nodes[i].transform.position - nodes[current].transform.position;
                float s = Vector2.Dot(d.normalized, v.normalized);
                if (s > score)
                {
                    score = s;
                    best = i;
                }
            }
            if (best >= 0 && !Refuse(best)) StartCoroutine(Walk(new List<int> { current, best }, false));
        }

        public void GoTo(int node)
        {
            if (walking || Refuse(node)) return;
            Sounds.Play(Sound.SelectLevel);
            List<int> route = Route(current, node);
            if (route == null || route.Count > JumpLevels) StartCoroutine(Jump(node));
            else StartCoroutine(Walk(route, true));
        }

        public void GoToLevel(LevelData level)
        {
            for (int i = 0; i < map.nodes.Length; i++)
                if (map.nodes[i].level == level)
                {
                    current = i;
                    Place();
                }
        }

        public void Celebrate(LevelData level, int newStars, bool first, Func<bool> ready)
        {
            int won = nodes.FindIndex(n => n.Level == level);
            if (won < 0) return;
            if (newStars > 0) nodes[won].CelebrateStars(newStars, ready);
            if (!first) return;
            for (int i = 0; i < nodes.Count; i++)
                if (Opens(won, i)) nodes[i].CelebrateUnlock(MapNodeView.StarsTime(newStars), ready);
        }

        public IEnumerator Congratulate()
        {
            float zoom = view.orthographicSize / ViewSize;
            Transform t = new GameObject("Congratulations").transform;
            t.SetParent(view.transform, false);
            SpriteRenderer words = t.gameObject.AddComponent<SpriteRenderer>();
            words.sprite = congratulations;
            words.sortingOrder = WordsOrder;
            float full = zoom * WordsWidth / congratulations.bounds.size.x;
            Sounds.Play(Sound.Congratulations);
            yield return Tween.Run(WordsPop, k =>
            {
                t.localScale = Vector3.one * full * Mathf.Lerp(WordsSmall, 1f, k);
                t.localPosition = new Vector3(0f, WordsAbove * zoom * (1f - k), 8f);
                words.color = new Color(1f, 1f, 1f, k);
            });
            yield return new WaitForSeconds(WordsShine);
            Transform shine = Instantiate(textSparkle, view.transform).transform;
            shine.localPosition = Vector3.forward * 6f;
            shine.localScale = Vector3.one * ShineSize * zoom;
            yield return new WaitForSeconds(WordsHold);
            StartCoroutine(FloatAway(words, zoom));
        }

        IEnumerator FloatAway(SpriteRenderer words, float zoom)
        {
            yield return Tween.Run(WordsLeave, k =>
            {
                words.transform.localPosition = new Vector3(0f, WordsRise * zoom * k, 8f);
                words.color = new Color(1f, 1f, 1f, 1f - k);
            });
            Destroy(words.gameObject);
        }

        public IEnumerator Snuggle(LevelData level)
        {
            return nodes.Find(n => n.Level == level).Snuggle(penguin);
        }

        public bool OpensBonus(LevelData level)
        {
            int won = nodes.FindIndex(n => n.Level == level);
            for (int i = 0; won >= 0 && i < nodes.Count; i++)
                if (nodes[i].Level != null && nodes[i].Level.bonus && Opens(won, i)) return true;
            return false;
        }

        bool Opens(int won, int i)
        {
            return Linked(won, i) && Unlocked(i) && !Completed(i) && !ReachedWithout(i, won);
        }

        bool Linked(int a, int b)
        {
            return Array.IndexOf(map.nodes[a].links, b) >= 0 || Array.IndexOf(map.nodes[b].links, a) >= 0;
        }

        bool ReachedWithout(int i, int without)
        {
            for (int k = 0; k < map.nodes.Length; k++) if (k != without && Completed(k) && Linked(k, i)) return true;
            return false;
        }

        List<int> Route(int from, int to)
        {
            Dictionary<int, int> came = new Dictionary<int, int> { { from, -1 } };
            Queue<int> open = new Queue<int>();
            open.Enqueue(from);
            while (open.Count > 0)
            {
                int n = open.Dequeue();
                if (n == to)
                {
                    List<int> route = new List<int>();
                    for (int k = n; k >= 0; k = came[k]) route.Insert(0, k);
                    return route;
                }
                foreach (int l in map.nodes[n].links)
                    if (!came.ContainsKey(l) && Unlocked(l))
                    {
                        came[l] = n;
                        open.Enqueue(l);
                    }
            }
            return null;
        }

        IEnumerator Walk(List<int> route, bool choose)
        {
            walking = true;
            looking = false;
            speed = Vector2.zero;
            List<Vector3> points = new List<Vector3> { penguin.transform.position };
            for (int i = 1; i < route.Count; i++) AddPath(route[i - 1], route[i], points);
            float total = 0f, bent = Vector3.Distance(points[0], WorldOf(map.nodes[route[0]].position, -3f));
            for (int i = 1; i < points.Count; i++) total += Vector3.Distance(points[i - 1], points[i]);
            for (int i = 1; i < route.Count; i++) bent += BendLength(route[i - 1], route[i]);
            if (total > 0.05f)
            {
                penguin.StartWalking();
                float gone = 0f, pace = WalkSpeed * total / Mathf.Max(total, bent);
                while (gone < total)
                {
                    gone += pace * Time.deltaTime;
                    Vector3 p = Along(points, gone);
                    penguin.StepTo(p);
                    Vector3 eye = Vector3.Lerp(view.transform.position, new Vector3(p.x, p.y, -30f), Time.deltaTime * 10f);
                    view.transform.position = Clamp(eye);
                    yield return null;
                }
                penguin.StopWalking();
            }
            current = route[route.Count - 1];
            walking = false;
            if (choose) Choose();
        }

        IEnumerator Jump(int node)
        {
            walking = true;
            looking = false;
            speed = Vector2.zero;
            Vector3 to = WorldOf(map.nodes[node].position, -3f);
            Vector3 eye = view.transform.position, end = Clamp(new Vector3(to.x, to.y, -30f));
            penguin.JumpTo(to);
            yield return Tween.Run(JumpPan, k => view.transform.position = Vector3.Lerp(eye, end, Tween.EaseInOut(k)));
            current = node;
            walking = false;
            Choose();
        }

        List<Vector3> Bends(int from, int to)
        {
            MapNodeData a = map.nodes[from];
            int k = Array.IndexOf(a.links, to);
            List<Vector3> bends = new List<Vector3>();
            if (k >= 0 && k * 2 + 1 < a.path.Length)
            {
                Vector2 b1 = a.path[k * 2], b2 = a.path[k * 2 + 1];
                if (b1 != Vector2.zero) bends.Add(WorldOf(b1, -3f));
                if (b2 != Vector2.zero) bends.Add(WorldOf(b2, -3f));
            }
            return bends;
        }

        float BendLength(int from, int to)
        {
            float length = 0f;
            Vector3 at = WorldOf(map.nodes[from].position, -3f);
            List<Vector3> bends = Bends(from, to);
            bends.Add(WorldOf(map.nodes[to].position, -3f));
            foreach (Vector3 p in bends)
            {
                length += Vector3.Distance(at, p);
                at = p;
            }
            return length;
        }

        void AddPath(int from, int to, List<Vector3> points)
        {
            Vector3 start = WorldOf(map.nodes[from].position, -3f), end = WorldOf(map.nodes[to].position, -3f);
            List<Vector3> bends = Bends(from, to);
            const int steps = 14;
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps, n = 1f - t;
                Vector3 p;
                if (bends.Count == 0) p = Vector3.Lerp(start, end, t);
                else if (bends.Count == 1) p = n * n * start + 2f * n * t * bends[0] + t * t * end;
                else p = n * n * n * start + 3f * n * n * t * bends[0] + 3f * n * t * t * bends[1] + t * t * t * end;
                points.Add(p);
            }
        }

        static Vector3 Along(List<Vector3> points, float distance)
        {
            for (int i = 1; i < points.Count; i++)
            {
                float d = Vector3.Distance(points[i - 1], points[i]);
                if (distance <= d) return d < 0.0001f ? points[i] : Vector3.Lerp(points[i - 1], points[i], distance / d);
                distance -= d;
            }
            return points[points.Count - 1];
        }

        public void ChooseFirstLevel()
        {
            LevelData level = map.nodes[current].level;
            if (level == null || level.Key != "1-1" || Completed(current)) return;
            Sounds.Play(Sound.SelectLevel);
            Choose();
        }

        void Choose()
        {
            MapNodeData n = map.nodes[current];
            if (n.kind == MapNodeKind.Portal) ZoneChosen?.Invoke(n.leadsToZone);
            else if (n.level != null) LevelChosen?.Invoke(n.level);
        }
    }
}
