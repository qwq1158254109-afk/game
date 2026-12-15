using UnityEngine;

namespace StudentGrowth
{
    // A single reply from an actual character. Nothing here reads story flags or owns input.
    [DisallowMultipleComponent]
    internal sealed class NpcReaction : MonoBehaviour
    {
        internal enum Face { Content, Delighted, Thanks }
        const float Duration = .9f;
        SpriteRenderer actor, bubble;
        Sprite icon;
        Texture2D paper;
        float started = -1f;
        float expires;

        internal static void Show(MapInteractionTarget target, Face face)
        {
            if (!target || !target.isActiveAndEnabled || !target.npc || !Application.isPlaying
                || target.GetComponentInChildren<NpcReaction>() != null) return;

            // Counter staff use their own renderer. The mother's sprite is under Visual.
            // Never fall back to an arbitrary child: it could be a prompt or the debug radius.
            var actor = target.GetComponent<SpriteRenderer>();
            if (!actor) actor = target.transform.Find("Visual")?.GetComponent<SpriteRenderer>();
            if (!actor || !actor.enabled || !actor.gameObject.activeInHierarchy || !actor.sprite || actor.color.a <= 0f) return;

            var host = new GameObject("NpcReaction") { hideFlags = HideFlags.DontSave };
            host.transform.SetParent(target.transform, false);
            var view = host.AddComponent<NpcReaction>();
            view.actor = actor;
            view.expires = Time.unscaledTime + 2f;
            view.bubble = host.AddComponent<SpriteRenderer>();
            view.bubble.enabled = false;
            view.bubble.sortingLayerID = actor.sortingLayerID;
            view.bubble.sortingOrder = 30001;
            view.Draw(face);
        }

        void LateUpdate()
        {
            if (!actor || !actor.enabled || !actor.gameObject.activeInHierarchy || !actor.sprite || actor.color.a <= 0f
                || SceneTransitionManager.HasActiveTransition)
            {
                Destroy(gameObject);
                return;
            }

            // EndDialogue can immediately hand off to another modal. Don't play behind it.
            if (GameplayInputGate.IsBlocked || PauseMenuRuntime.BlocksGameplayNavigation)
            {
                if (started >= 0f || Time.unscaledTime > expires) Destroy(gameObject);
                return;
            }
            if (started < 0f) started = Time.unscaledTime;
            float remaining = Duration - (Time.unscaledTime - started);
            if (remaining <= 0f) { Destroy(gameObject); return; }

            var bounds = actor.bounds;
            // Leave the middle clear for the existing nearby marker, even on the 64px adult.
            transform.position = new Vector3(bounds.center.x + .72f, bounds.max.y + .0625f, bounds.center.z);
            bubble.color = new Color(1f, 1f, 1f, Mathf.Clamp01(remaining / .15f));
            bubble.enabled = true;
        }

        // Original 19 x 17 pixel speech bubbles: relaxed eyes, delighted grin, polite smile.
        void Draw(Face face)
        {
            bool joy = face == Face.Delighted;
            bool smile = face == Face.Thanks;
            string[] rows = {
                "....###########....",
                "..##wwwwwwwwwww##..",
                ".#wwwwwwwwwwwwwww#.",
                ".#wpppppppppppppp#.",
                "#wppppppppppppppps#",
                joy ? "#wpp#ppppppppp#pps#" : smile ? "#wppppppppppppppps#" : "#wppp##ppppp##ppps#",
                joy ? "#wppp#ppppppp#ppps#" : smile ? "#wppp##ppppp##ppps#" : "#wpp#pp#ppp#pp#pps#",
                joy ? "#wpp#ppppppppp#pps#" : smile ? "#wppp##ppppp##ppps#" : "#wppppppppppppppps#",
                joy ? "#wprrpp#####pprrps#" : "#wprrppppppppprrps#",
                joy ? "#wppppp#rrr#ppppps#" : "#wppppp#ppp#ppppps#",
                "#wpppppp###pppppps#",
                ".#pppppppppppppps#.",
                ".#ssppppppppppsss#.",
                "..##sssssssssss##..",
                "....#ss########....",
                "...#s##............",
                "...##.............."
            };
            int width = rows[0].Length, height = rows.Length;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[(height - 1 - y) * width + x] = rows[y][x] switch
                {
                    '#' => new Color32(82, 48, 42, 255),
                    'w' => new Color32(255, 253, 233, 255),
                    'p' => new Color32(255, 235, 185, 255),
                    's' => new Color32(222, 165, 105, 255),
                    'r' => new Color32(236, 134, 109, 255),
                    _ => default
                };
            paper = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            paper.SetPixels32(pixels);
            paper.Apply(false, true);
            icon = Sprite.Create(paper, new Rect(0, 0, width, height), new Vector2(.5f, 0), 24, 0, SpriteMeshType.FullRect);
            icon.name = "NpcReaction_" + face;
            icon.hideFlags = HideFlags.DontSave;
            bubble.sprite = icon;
        }

        void OnDestroy()
        {
            if (icon) Destroy(icon);
            if (paper) Destroy(paper);
        }
    }
}
