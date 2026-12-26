using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    /// <summary>Summer-only dressing of the real rooms. No new targets, save fields, colliders or cameras.</summary>
    [DisallowMultipleComponent]
    public sealed partial class SummerInterior : MonoBehaviour
    {
        private readonly List<Object> owned = new List<Object>();
        private readonly List<SpriteRenderer> replaced = new List<SpriteRenderer>();
        private readonly Dictionary<string, SpriteRenderer> cues = new Dictionary<string, SpriteRenderer>();
        private Transform room;
        private FullscreenMapSceneController map;
        private bool store;
        private SpriteRenderer sun;
        private SpriteRenderer foldedPlane, foldGlint;
        private int origin;

        public static void Install(FullscreenMapSceneController host, GameSessionState state)
        {
            if (!host || !SummerHomeOpening.IsActive(state) || host.TryGetComponent<SummerInterior>(out _)) return;
            string scene = host.gameObject.scene.name;
            if (scene != "HomeStudyRoomScene" && scene != "HomeLivingRoomScene" && scene != "HomeBedroomScene" &&
                scene != "HomeKitchenScene" && scene != "ShopMapScene") return;
            bool shop = scene == "ShopMapScene";
            var root = host.transform.Find(shop ? "ShopMapRpgRoot" : "HomeMapRpgRoot");
            if (!root || (shop && !root.Find("InteractableObjects/ShopOwnerObject"))) return;
            var view = host.gameObject.AddComponent<SummerInterior>();
            view.map = host;
            view.store = shop;
            view.origin = shop ? 384 : 448;
            view.room = new GameObject("Summer interior").transform;
            view.room.SetParent(root, false);
            SummerInteriorInk.Paint(scene, view.Mount);
            if (shop)
            {
                // Old promotional art is only hidden, not deactivated. Its physical footprints, exits
                // and the live shopkeeper with the native interaction marker are scene-owned.
                view.HideArt(root, "EditableShopProps");
                view.HideArt(root, "EditableWallDecor");
                view.HideArt(root, "InteractableObjects/ShopCounterObject");
                view.HideArt(root, "InteractableObjects/ExitDoorObject/Visual");
                view.HideArt(root, "InteractableObjects/CapsuleMachineObject");
            }
            else
            {
                if (scene == "HomeStudyRoomScene")
                {
                    view.HideArt(root, "InteractableObjects/DeskObject/Visual");
                    view.HideArt(root, "Figure3RoomArt/FloorShade/HomeKeepsakes/ViewBetweenBlinds");
                }
                view.FindLighting(root);
            }
            view.Apply(state);
        }

        private void FindLighting(Transform root)
        {
            var light = root.Find("Figure3RoomArt/FloorShade/HomeKeepsakes/SunOnBoards");
            if (light) sun = light.GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            // HomeRoomDressing creates its window on enable; tolerate the opposite enable order.
            if (store || !room || !map || sun) return;
            FindLighting(room.parent);
            if (cues.ContainsKey("Notebook")) HideArt(room.parent, "Figure3RoomArt/FloorShade/HomeKeepsakes/ViewBetweenBlinds");
            if (map.sessionState != null) Apply(map.sessionState);
        }

        private void HideArt(Transform parent, string path)
        {
            Transform element = parent.Find(path);
            if (!element) return;
            foreach (var r in element.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (r.forceRenderingOff) continue;
                replaced.Add(r);
                r.forceRenderingOff = true;
            }
        }

        public static void Refresh(FullscreenMapSceneController map, GameSessionState state)
        {
            if (map && map.TryGetComponent<SummerInterior>(out var view)) view.Apply(state);
        }

        private void Apply(GameSessionState state)
        {
            if (!room) return;
            bool active = SummerHomeOpening.IsActive(state) && state.summerStory != null;
            if (room.gameObject.activeSelf != active)
            {
                room.gameObject.SetActive(active);
                foreach (var r in replaced) if (r) r.forceRenderingOff = active;
            }
            var t = active ? state.summerStory : null;
            bool rain = SummerStory.IsWet(t);
            if (sun) sun.forceRenderingOff = rain;
            if (t == null) return;
            bool dark = state.timeActionState?.currentPeriod == TimePeriod.Night ||
                        state.timeActionState?.currentPeriod == TimePeriod.Evening;
            Toggle("Rain", rain);
            Toggle("Summer light", !rain && !dark);
            Toggle("Dusk", dark && !rain);
            if (store)
            {
                Toggle("Last ice", t.iceDay != t.day);
                return;
            }
            if (!cues.ContainsKey("Notebook")) return;
            Toggle("Plane in window", t.day == 1 && !state.HasStoryFlag(SummerHomeOpening.Read) &&
                (!state.HasStoryFlag(SummerHomeOpening.PassedBy) || t.planeLeftAtHome) && !t.gaveBackPlane);
            Toggle("Eraser", t.pinnedPage);
            Toggle("Wish", t.wroteWish || !string.IsNullOrEmpty(t.essay));
            Toggle("Envelope", t.letterWhere == "drawer");
            Toggle("Runway", t.airport);
            bool tin = t.airportBox;
            Shift("Stool", t.airport && !tin, t.target);
            Shift("Biscuit tin", t.airport && tin, t.target);
            int latest = 0;
            bool visiblePlane = false;
            int marks = 0, repeats = 0, clips = 0;
            if (t.flights != null)
            {
                for (int i=t.flights.Count-1; i>=0; --i)
                {
                    var f = t.flights[i];
                    if (f == null || !f.floor || f.landing < 1 || f.landing > 6) continue;
                    if (latest == 0)
                    {
                        // After looking under the bed the next plane is a different one.
                        // Keep the chalk, not the old airframe, until the next throw.
                        latest = f.landing;
                        visiblePlane = f.plane == t.pilot;
                    }
                    int bit = 1 << f.landing;
                    repeats |= marks & bit;
                    marks |= bit;
                    if (f.pairedMarks) clips |= bit;
                }
            }
            for (int n=1;n<=6;n++)
            {
                Toggle("Mark "+n, (marks & (1<<n)) != 0);
                Toggle("Again "+n, (repeats & (1<<n)) != 0);
                Toggle("Clips "+n, (clips & (1<<n)) != 0);
            }
            bool onTop = latest == t.target;
            Shift("Flight", t.airport && visiblePlane && !onTop, latest);
            Shift("Landed", t.airport && visiblePlane && onTop && (!t.movedAirport || t.landedAfterMove), latest);
        }

        private void Shift(string id, bool show, int seam)
        {
            var r = cues[id];
            r.enabled = show && seam >= 1 && seam <= 6;
            if (!r.enabled) return;
            var pos = r.transform.localPosition;
            pos.x = (SummerInteriorInk.Seam(seam)-origin)/32f;
            r.transform.localPosition = pos;
        }

        private void Toggle(string key, bool on)
        {
            if (cues.TryGetValue(key, out var r)) r.enabled = on;
        }

        private void Mount(SummerInteriorInk p)
        {
            var layer = new GameObject(p.label).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(room, false);
            layer.transform.localPosition = new Vector3((p.x + p.w*.5f - origin)/32f, (256 - p.y - p.h*.5f)/32f, 0);
            layer.sortingOrder = p.order;
            var tex = new Texture2D(2*p.w,2*p.h,TextureFormat.RGBA32,false) {
                filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp, name=p.label };
            var dest = tex.GetRawTextureData<Color32>();
            for (int i=0;i<p.colors.Length;i++)
            {
                int c=p.colors[i];
                int j=(p.h-1-i/p.w)*4*p.w+2*(i%p.w);
                Color32 color = c == 0 ? default : new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,p.opacity);
                dest[j]=dest[j+1]=dest[j+2*p.w]=dest[j+2*p.w+1]=color;
            }
            tex.Apply(false,true);
            var sp = Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),64,0,SpriteMeshType.FullRect);
            sp.name=p.label;
            owned.Add(sp);
            owned.Add(tex);
            layer.sprite=sp;
            cues.Add(p.label, layer);
            if(p.label=="Plane in window")
            {
                foldedPlane=layer;
                // A few actual map pixels catch the light on the folded ridge. Bind to
                // the existing artwork, never to another trigger or an invented item.
                foldGlint=new GameObject("FoldGlint").AddComponent<SpriteRenderer>();
                foldGlint.transform.SetParent(layer.transform,false);
                foldGlint.transform.localPosition=new Vector3(4f/32f,0,0);
                foldGlint.sprite=SummerHudPrint.IconSprite("fold-glint");
                foldGlint.transform.localScale=Vector3.one*(foldGlint.sprite.pixelsPerUnit/32f);
                foldGlint.sortingLayerID=layer.sortingLayerID;foldGlint.sortingOrder=layer.sortingOrder+1;
                foldGlint.enabled=false;
            }
            if (p.fade)
            {
                var fade = layer.gameObject.AddComponent<MapSpriteOcclusionFader>();
                fade.boundsPadding = new Vector2(-Mathf.Min(1.45f, p.w/64f), .02f);
                if (map.playerController) fade.playerRenderer = map.playerController.spriteRenderer;
            }
        }

        private void LateUpdate()
        {
            if(!foldGlint || !foldedPlane || !map) return;
            var player=map.playerController;
            var focus=player && player.facingInteractor ? player.facingInteractor.currentTarget : null;
            bool readable=foldedPlane.enabled && foldedPlane.gameObject.activeInHierarchy && !foldedPlane.forceRenderingOff &&
                !GameplayInputGate.IsBlocked && !SceneTransitionManager.HasActiveTransition && !SummerWorldMap.IsOpen &&
                player && player.facingInteractor && !focus && (!player.interactionFlowController || !player.interactionFlowController.debugVisible);
            // Intermittent, two ink levels instead of a floating quest beacon. When
            // a real local key bubble owns attention it immediately replaces this cue.
            float t=Mathf.Repeat(Time.unscaledTime,2.6f);
            bool show=readable && t<.30f;
            if(foldGlint.enabled!=show) foldGlint.enabled=show;
            if(show) foldGlint.color=new Color32(255,254,240,(byte)(t>.07f&&t<.20f?220:120));
        }

        private void OnDestroy()
        {
            foreach (var r in replaced) if (r) r.forceRenderingOff = false;
            if (sun) sun.forceRenderingOff = false;
            if (room && room != transform) Destroy(room.gameObject);
            foreach (var item in owned) if (item) Destroy(item);
        }
    }
}

