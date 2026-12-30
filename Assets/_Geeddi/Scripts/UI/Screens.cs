using UnityEngine;
using UnityEngine.UI;

namespace Geeddi
{
    public enum Page { Main, Story, Map, Unlock, Levels, Settings, Pause, GameOver, LevelComplete, Ending }

    /// <summary>
    /// Every screen except the game itself. Open(page) throws the old screen away and builds the
    /// new one, so each screen is one short method below.
    /// </summary>
    public class Screens : MonoBehaviour
    {
        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f), Top = new Vector2(0.5f, 1f), Bottom = new Vector2(0.5f, 0f);

        // Which sentences each story has, and which world is behind each one.
        static readonly string[][] Tales =
        {
            new[] { "The girl and her family walk with their animals across the dry land.",
                    "One evening the wind covers the path. When it clears, she is alone.",
                    "On an old rock wall, painted animals seem to watch her. She begins the long walk home." },
            new[] { "Beyond the plain, a cave opens in the rock. Its walls are full of paintings." },
            new[] { "She leaves the cave at night. Something is following her." },
            new[] { "Dawn comes. She can smell the sea." },
            new[] { "Across the water she sees the roofs of the old town." },
        };
        static readonly int[][] TaleWorlds = { new[] { 0, 2, 1 }, new[] { 1 }, new[] { 2 }, new[] { 3 }, new[] { 4 } };

        GameManager game;
        RectTransform root;
        Page page, settingsFrom;
        int world, tale, talePage;
        bool eraseAsked, storyWaits;

        public Page Current { get { return page; } }

        public static Screens Create(GameManager game)
        {
            var s = UiKit.MakeCanvas("Screens", 100).gameObject.AddComponent<Screens>();
            s.game = game;
            return s;
        }

        public void Close()
        {
            if (root != null)
            {
                root.gameObject.SetActive(false); // it goes at the end of the frame, and until then a second finger could still press it
                Destroy(root.gameObject);
            }
            root = null;
        }

        public void Open(Page next)
        {
            Close();
            page = next;
            root = UiKit.Box(next.ToString(), transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            switch (next)
            {
                case Page.Main: Main(); break;
                case Page.Story: Story(); break;
                case Page.Map: Map(); break;
                case Page.Unlock: Unlock(); break;
                case Page.Levels: Levels(); break;
                case Page.Settings: Settings(); break;
                case Page.Pause: Pause(); break;
                case Page.GameOver: GameOver(); break;
                case Page.LevelComplete: LevelComplete(); break;
                case Page.Ending: Ending(); break;
            }
        }

        void Update()
        {
            // The Android back button goes one step back on every screen.
            if (root == null || !GameInput.ConsumeBack()) return;
            switch (page)
            {
                case Page.Main: Application.Quit(); break;
                case Page.Story: EndStory(); break;
                case Page.Map: Open(Page.Main); break;
                case Page.Unlock: storyWaits = false; Open(Page.Map); break;
                case Page.Levels: Open(Page.Map); break;
                case Page.Settings: Open(settingsFrom); break;
                case Page.Pause: game.Resume(); break;
                case Page.GameOver:
                case Page.LevelComplete: ToMap(); break;
                case Page.Ending: Open(Page.Main); break;
            }
        }

        // ---------- shared pieces ----------

        void Veil() { UiKit.Panel(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, UiKit.Veil, false); }

        Text Title(string text, float y, int size)
        {
            var t = UiKit.Label(root, Loc.T(text), Mid, new Vector2(0f, y), new Vector2(1100f, 110f), size, TextAnchor.MiddleCenter, UiKit.Cream);
            t.fontStyle = FontStyle.Bold;
            if (page != Page.Ending) UiKit.Weave(root, Mid, new Vector2(0f, y - size * 0.72f), 336f, UiKit.Orange);
            return UiKit.Shade(t);
        }

        Text Line(string text, float y)
        {
            return UiKit.Shade(UiKit.Label(root, text, Mid, new Vector2(0f, y), new Vector2(1000f, 80f), 30, TextAnchor.MiddleCenter, UiKit.Cream));
        }

        void Choice(string text, float x, float y, bool main, System.Action click)
        {
            UiKit.Button(root, Loc.T(text), Mid, new Vector2(x, y), new Vector2(360f, 84f), main, click);
        }

        void Header(string text, Page back)
        {
            var safe = UiKit.SafeArea(root);
            var t = UiKit.Label(safe, Loc.T(text), Top, new Vector2(0f, -62f), new Vector2(800f, 90f), 54, TextAnchor.MiddleCenter, UiKit.Cream);
            t.fontStyle = FontStyle.Bold;
            UiKit.Shade(t);
            UiKit.IconButton(safe, "arrow", new Vector2(0f, 1f), new Vector2(70f, -62f), 180f, () => Open(back));
            UiKit.IconButton(safe, "gear", Vector2.one, new Vector2(-70f, -62f), 0f, ToSettings);
        }

        void ToSettings()
        {
            settingsFrom = page;
            eraseAsked = false; // the question must always be asked again
            Open(Page.Settings);
        }

        void ToMap()
        {
            game.LeaveLevel();
            Open(Page.Map);
        }

        // ---------- the pictures behind the menus ----------

        /// <summary>A strip of ground with people on it. The camera looks at x = 40.</summary>
        GameObject Stage(int worldIndex)
        {
            var go = new GameObject("Picture");
            var w = game.database.worlds[worldIndex];
            // The ground comes along with the camera, so it never ends, however long a menu stays open.
            Shapes.Make("Ground", go.transform, Shapes.Square, w.ground, new Vector2(40f, -20f), new Vector2(400f, 40f), 1)
                .gameObject.AddComponent<Actor>().keepWithCamera = true;
            Shapes.Make("Edge", go.transform, Shapes.Square, w.rim, new Vector2(40f, -0.05f), new Vector2(400f, 0.1f), 2)
                .gameObject.AddComponent<Actor>().keepWithCamera = true;
            return go;
        }

        static Actor Person(GameObject stage, float x, float size, int facing, float walk, float wave, bool man, string cloth)
        {
            var f = Figure.Create(stage.transform, Shapes.Hex(cloth), man, 10);
            f.transform.position = new Vector3(x, 0f, 0f);
            f.transform.localScale = new Vector3(size * facing, size, 1f);
            var a = f.gameObject.AddComponent<Actor>();
            a.figure = f;
            a.walk = walk;
            a.wave = wave;
            return a;
        }

        const string Red = "#d8362f";

        /// <summary>The family's camel, carrying their packed house.</summary>
        static void Camel(GameObject stage, float x, float size)
        {
            var c = Shapes.Make("Camel", stage.transform, Art.Get("camel"), Shapes.Hex("#1a0823"), new Vector2(x, 0f), new Vector2(size, size), 7);
            Shapes.Make("Load", c.transform, Art.Get("camelLoad"), Shapes.Hex("#4f1c36"), Vector2.zero, Vector2.one, 8);
            Shapes.Make("Cloth", c.transform, Art.Get("camelCloth"), Shapes.Hex("#ffb04f"), Vector2.zero, Vector2.one, 9);
            c.gameObject.AddComponent<Actor>().keepWithCamera = true;
        }

        // ---------- the screens ----------

        void Main()
        {
            var stage = Stage(0);
            // She walks between the name and the buttons, which are closer together on a narrow screen.
            float shape = Screen.width / (float)Mathf.Max(1, Screen.height), half = Mathf.Max(5f * shape, CameraFollow.LeastHalfWidth);
            float buttons = 40f + half - 425f * 2f * half / Mathf.Max(1280f, 720f * shape);
            float girl = Mathf.Min(41.8f, buttons - 1.3f);
            Person(stage, girl, 1.9f, 1, 3f, 0f, false, Red).keepWithCamera = true;
            Camel(stage, girl - 4.6f, 1.35f);
            game.ShowPicture(0, 0.8f, stage);
            var left = new Vector2(0f, 1f);
            var t = UiKit.Label(root, "Geeddi", left, new Vector2(360f, -120f), new Vector2(560f, 140f), 116, TextAnchor.MiddleLeft, UiKit.Cream);
            t.fontStyle = FontStyle.Bold;
            UiKit.Shade(t);
            UiKit.Shade(UiKit.Label(root, Loc.T("The journey home"), left, new Vector2(364f, -210f), new Vector2(560f, 60f), 34, TextAnchor.MiddleLeft, UiKit.Cream));
            UiKit.Weave(root, left, new Vector2(276f, -256f), 384f, UiKit.Orange);

            var right = new Vector2(1f, 0.5f);
            var size = new Vector2(330f, 90f);
            UiKit.Button(root, Loc.T("Play"), right, new Vector2(-260f, 110f), size, true, () =>
            {
                if (SaveGame.Data.introSeen) Open(Page.Map);
                else Tell(0);
            });
            UiKit.Button(root, Loc.T("Story"), right, new Vector2(-260f, 0f), size, false, () => Tell(0));
            UiKit.Button(root, Loc.T("Settings"), right, new Vector2(-260f, -110f), size, false, ToSettings);
        }

        /// <summary>Starts a story. 0 is the beginning, 1 to 4 lead into Worlds 2 to 5.</summary>
        void Tell(int which)
        {
            tale = which;
            talePage = 0;
            Open(Page.Story);
        }

        void Story()
        {
            int w = TaleWorlds[tale][talePage];
            var stage = Stage(w);
            bool follow = true;
            if (tale == 0 && talePage == 0)
            {
                Person(stage, 38.5f, 1.95f, 1, 3f, 0f, true, "#ffab4a").keepWithCamera = follow;
                Person(stage, 40.6f, 1.85f, 1, 3f, 0f, false, "#ffd59a").keepWithCamera = follow;
                Person(stage, 42.4f, 1.4f, 1, 3f, 0f, false, Red).keepWithCamera = follow;
                Camel(stage, 34.4f, 1.4f);
            }
            else
            {
                Person(stage, 39.5f, 1.7f, 1, w == 2 && tale == 0 ? 0f : 3f, 0f, false, Red).keepWithCamera = follow;
                if (tale == 2)
                {
                    var q = Shapes.Make("Qori", stage.transform, Art.Get("qori1"), Shapes.Hex("#0c0519"), new Vector2(33f, 0f), new Vector2(1.5f, 1.5f), 9);
                    Shapes.Make("Eye", q.transform, Art.Get("qoriEye"), Shapes.Hex("#ffd33d"), Vector2.zero, Vector2.one, 10);
                    q.gameObject.AddComponent<Actor>().keepWithCamera = follow;
                }
            }
            game.ShowPicture(w, w == 2 && tale == 0 ? 0f : 0.8f, stage);

            bool last = talePage == Tales[tale].Length - 1;
            Caption(Loc.T(Tales[tale][talePage]));
            var safe = UiKit.SafeArea(root);
            UiKit.Button(safe, Loc.T(last ? "Continue" : "Next"), new Vector2(1f, 0f), new Vector2(-190f, 70f), new Vector2(280f, 80f), true, () =>
            {
                if (last) EndStory();
                else { talePage++; Open(Page.Story); }
            });
            if (!last) UiKit.Button(safe, Loc.T("Skip"), Vector2.zero, new Vector2(190f, 70f), new Vector2(280f, 80f), false, EndStory);
        }

        void Caption(string text)
        {
            var band = UiKit.Panel(root, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 120f), new Vector2(0f, 240f), new Color(0.09f, 0.03f, 0.13f, 0.82f), false);
            UiKit.Weave(band.transform, Top, new Vector2(0f, 0f), 1920f, UiKit.Orange);
            UiKit.Label(band.transform, text, Mid, new Vector2(0f, 48f), new Vector2(1100f, 110f), 34, TextAnchor.MiddleCenter, UiKit.Cream);
        }

        void EndStory()
        {
            if (tale == 0 && !SaveGame.Data.introSeen)
            {
                SaveGame.Data.introSeen = true;
                SaveGame.Save();
            }
            Open(Page.Map);
        }

        void Map()
        {
            game.HidePicture(); // the five slices cover it
            UiKit.Panel(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, UiKit.Dark, false).raycastTarget = false; // the lines between them
            var worlds = game.database.worlds;
            for (int i = 0; i < worlds.Length; i++)
            {
                int index = i;
                var w = worlds[i];
                bool open = SaveGame.LevelOpen(i, 0);
                float a = i / (float)worlds.Length, b = (i + 1) / (float)worlds.Length;
                var slice = UiKit.Panel(root, new Vector2(a, 0f), new Vector2(b, 1f), Vector2.zero, new Vector2(-6f, 0f), Color.white, false);
                slice.sprite = Shapes.Gradient(w.sky, null);
                var dark = UiKit.Panel(slice.transform, Vector2.zero, new Vector2(1f, 0.36f), Vector2.zero, Vector2.zero, w.ground, false);
                dark.raycastTarget = false;
                string[] signs = { "camelPacked", "wallCow", "qori1", "beden", "oldTown" };
                Color ink = Color.Lerp(w.ground, w.near, 0.35f);
                UiKit.Icon(slice.transform, signs[i % signs.Length], open ? ink : Color.Lerp(ink, Color.gray, 0.3f), new Vector2(0.5f, 0.36f), new Vector2(0f, 82f), 170f);

                int finished = 0;
                for (int l = 0; l < w.levels.Length; l++) if (SaveGame.Best(i, l) >= 0) finished++;
                var name = UiKit.Label(slice.transform, Loc.T(w.displayName), new Vector2(0.5f, 0f), new Vector2(0f, 165f), new Vector2(230f, 90f), 32, TextAnchor.MiddleCenter, UiKit.Cream);
                name.fontStyle = FontStyle.Bold;
                UiKit.Label(slice.transform, open ? finished + " / " + w.levels.Length + " " + Loc.T("done") : Loc.T("Locked"), new Vector2(0.5f, 0f), new Vector2(0f, 95f), new Vector2(230f, 50f), 26, TextAnchor.MiddleCenter, UiKit.Orange);
                if (!open) UiKit.Icon(slice.transform, "lock", UiKit.Cream, new Vector2(0.5f, 0f), new Vector2(0f, 42f), 46f);
                UiKit.Clickable(slice, () => ChooseWorld(index));
            }
            Header("World map", Page.Main);
        }

        void ChooseWorld(int index)
        {
            if (index > 0 && !Store.Unlocked && !SaveGame.LevelOpen(index, 0)) { Open(Page.Unlock); return; }
            if (!SaveGame.LevelOpen(index, 0)) { Sound.Play("nothing"); return; }
            world = index;
            Open(Page.Levels);
        }

        void Levels()
        {
            game.ShowPicture(world, 0.6f, Stage(world));
            var w = game.database.worlds[world];
            for (int i = 0; i < w.levels.Length; i++)
            {
                int index = i;
                bool open = SaveGame.LevelOpen(world, i);
                int best = SaveGame.Best(world, i);
                var card = UiKit.Panel(root, Mid, Mid, new Vector2((i - 1) * 330f, 55f), new Vector2(300f, 260f), open ? UiKit.Cream : new Color(0.75f, 0.68f, 0.66f, 0.85f), true);
                var number = UiKit.Label(card.transform, (i + 1).ToString(), Mid, new Vector2(0f, 62f), new Vector2(200f, 110f), 78, TextAnchor.MiddleCenter, UiKit.Dark);
                number.fontStyle = FontStyle.Bold;
                UiKit.Label(card.transform, Loc.T(w.levels[i].displayName), Mid, new Vector2(0f, -28f), new Vector2(280f, 60f), 30, TextAnchor.MiddleCenter, UiKit.Dark).fontStyle = FontStyle.Bold;
                if (open)
                    UiKit.Label(card.transform, best >= 0 ? best + " " + Loc.T("beads") : Loc.T("Not played"), Mid, new Vector2(0f, -84f), new Vector2(280f, 50f), 26, TextAnchor.MiddleCenter, Shapes.Hex("#8f2418"));
                else UiKit.Icon(card.transform, "lock", UiKit.Dark, Mid, new Vector2(0f, -84f), 44f);
                UiKit.Clickable(card, () =>
                {
                    if (open) game.StartLevel(world, index);
                    else Sound.Play("nothing");
                });
            }
            Fact("Danger", w.danger, -360f);
            Fact("Enemy", w.enemy, 0f);
            Fact("Painting", w.power, 360f);
            Header(w.displayName, Page.Map);
        }

        void Fact(string head, string text, float x)
        {
            UiKit.Label(root, Loc.T(head), Bottom, new Vector2(x, 138f), new Vector2(340f, 40f), 24, TextAnchor.MiddleCenter, UiKit.Orange);
            UiKit.Label(root, Loc.T(text), Bottom, new Vector2(x, 92f), new Vector2(340f, 70f), 28, TextAnchor.MiddleCenter, UiKit.Cream);
        }

        void Unlock()
        {
            game.ShowPicture(4, 0.3f, Stage(4));
            Veil();
            Title("Continue the journey", 200f, 64);
            Line(Loc.T("Open worlds 2 to 5 and the ending."), 110f);
            Line(Loc.T(Store.TestMode ? "Test version: nothing is paid." : "One payment. No ads."), 60f);
            Choice("Unlock all worlds", -200f, -40f, true, () => Store.Buy(AfterUnlock));
            Choice("Not now", 200f, -40f, false, () => { storyWaits = false; Open(Page.Map); });
            Choice("Restore purchase", 0f, -150f, false, () => Store.Restore(AfterUnlock));
        }

        /// <summary>After World 1 the story goes on. From the map she simply returns to the map.</summary>
        void AfterUnlock(bool ok)
        {
            bool tell = ok && storyWaits;
            storyWaits = false;
            if (tell) Tell(1);
            else Open(Page.Map);
        }

        void Settings()
        {
            if (game.State == GameState.Menu) game.ShowPicture(0, 0.3f, Stage(0));
            Veil();
            Title("Settings", 270f, 60);
            var d = SaveGame.Data;
            Switch("Music", 170f, d.music, "On", "Off", on => { d.music = on; SaveGame.Save(); Sound.Music(game.State == GameState.Menu ? 0 : game.World); });
            Switch("Sound effects", 75f, d.sound, "On", "Off", on => { d.sound = on; SaveGame.Save(); });
            Switch("Language", -20f, d.somali, "Somali", "English", SaveGame.SetSomali);
            if (d.somali && Loc.MissingSomali > 0) Line("Somali text is not written yet, so English is shown.", -80f);

            if (game.State == GameState.Menu)
            {
                Choice(eraseAsked ? "Tap again to erase" : "Erase progress", -200f, -150f, false, () =>
                {
                    if (eraseAsked) SaveGame.EraseProgress();
                    eraseAsked = !eraseAsked;
                    Open(Page.Settings);
                });
                if (Store.TestMode)
                    UiKit.Button(root, d.openAll ? "Test: all levels open" : "Test: open all levels", Mid, new Vector2(200f, -150f), new Vector2(360f, 84f), false, () =>
                    {
                        d.openAll = !d.openAll;
                        SaveGame.Save();
                        Open(Page.Settings);
                    });
            }
            Choice("Back", 0f, -260f, true, () => { eraseAsked = false; Open(settingsFrom); });
        }

        void Switch(string label, float y, bool value, string yes, string no, System.Action<bool> set)
        {
            UiKit.Label(root, Loc.T(label), Mid, new Vector2(-240f, y), new Vector2(360f, 70f), 32, TextAnchor.MiddleLeft, UiKit.Cream);
            for (int i = 0; i < 2; i++)
            {
                bool on = i == 0;
                UiKit.Button(root, Loc.T(on ? yes : no), Mid, new Vector2(90f + i * 210f, y), new Vector2(195f, 72f), value == on, () =>
                {
                    set(on);
                    Open(Page.Settings);
                });
            }
        }

        string WhereAmI { get { return Loc.T(game.CurrentWorld.displayName) + ", " + Loc.T(game.CurrentLevel.displayName); } }

        void Pause()
        {
            Veil();
            Title("Paused", 240f, 70);
            Line(WhereAmI, 155f);
            Choice("Resume", 0f, 80f, true, game.Resume);
            Choice("Restart level", 0f, -20f, false, game.RestartLevel);
            Choice("Settings", 0f, -120f, false, ToSettings);
            Choice("World map", 0f, -220f, false, ToMap);
        }

        void GameOver()
        {
            Veil();
            Title("Game over", 170f, 90);
            Line(Loc.T("No lives left. The level starts again."), 70f);
            Choice("Try again", -200f, -60f, true, game.RestartLevel);
            Choice("World map", 200f, -60f, false, ToMap);
        }

        void LevelComplete()
        {
            Veil();
            Title("Level complete", 200f, 78);
            Line(WhereAmI, 103f);
            for (int i = 0; i < 3; i++)
                UiKit.Icon(root, "heart", i < game.Lives ? Shapes.Hex("#ff5a45") : new Color(1f, 0.92f, 0.8f, 0.25f), Mid, new Vector2(-190f + i * 58f, 35f), 50f);
            UiKit.Icon(root, "bead", Shapes.Hex("#ff9d1e"), Mid, new Vector2(60f, 35f), 40f);
            UiKit.Label(root, game.Beads + " / " + game.BeadTotal, Mid, new Vector2(170f, 35f), new Vector2(160f, 60f), 38, TextAnchor.MiddleLeft, UiKit.Cream);
            bool lastLevel = game.Level >= game.CurrentWorld.levels.Length - 1;
            Choice(lastLevel ? "Continue" : "Next level", -390f, -90f, true, () => AfterLevel(lastLevel));
            Choice("Play again", 0f, -90f, false, game.RestartLevel);
            Choice("World map", 390f, -90f, false, ToMap);
        }

        void AfterLevel(bool lastLevel)
        {
            if (!lastLevel) { game.StartLevel(game.World, game.Level + 1); return; }
            int next = game.World + 1;
            game.LeaveLevel();
            if (next >= game.database.worlds.Length) Open(Page.Ending);
            else if (!Store.Unlocked && !SaveGame.LevelOpen(next, 0)) { storyWaits = true; Open(Page.Unlock); }
            else Tell(next);
        }

        void Ending()
        {
            var stage = Stage(4);
            var t = stage.transform;
            // The house, with a warm doorway.
            Color wall = Shapes.Hex("#2a1038");
            Shapes.Make("House", t, Shapes.Square, wall, new Vector2(45.5f, 2.9f), new Vector2(7.6f, 5.8f), 3);
            for (int i = 0; i < 8; i++) Shapes.Make("Top", t, Shapes.Square, wall, new Vector2(42.1f + i * 0.97f, 6f), new Vector2(0.5f, 0.4f), 3);
            for (int i = 0; i < 2; i++)
            {
                Shapes.Make("Side", t, Art.Get("carvedDoor"), Shapes.Hex("#5a2430"), new Vector2(42.9f + i * 5.2f, 0f), new Vector2(0.9f, 1.25f), 4);
                Shapes.Make("Carving", t, Art.Get("carving"), Shapes.Hex("#d98a3c"), new Vector2(42.9f + i * 5.2f, 0f), new Vector2(0.9f, 1.25f), 4);
            }
            for (int i = 0; i < 3; i++) Shapes.Make("Rosette", t, Art.Get("rosette"), Shapes.Hex("#d98a3c"), new Vector2(43.2f + i * 2.3f, 5.1f), Vector2.one, 4);
            Shapes.Make("Light", t, Shapes.Glow, new Color(1f, 0.75f, 0.35f, 0.7f), new Vector2(45f, 2f), new Vector2(11f, 9f), 4);
            var door = Art.Get("door");
            Shapes.Make("Door", t, door, Shapes.Hex("#ffb04f"), new Vector2(45f, 0f), Vector2.one, 5);
            Shapes.Make("DoorLight", t, door, Shapes.Hex("#ffeccb"), new Vector2(45f, 0f), new Vector2(0.68f, 0.85f), 6);
            Person(stage, 45.6f, 2f, -1, 0f, 0f, true, "#ffab4a");
            Person(stage, 43.6f, 1.95f, -1, 0f, 1f, false, "#f08a3c");
            Person(stage, 41.9f, 1.1f, -1, 0f, 1f, true, "#ffd59a");
            var girl = Person(stage, 34f, 1.5f, 1, 2.2f, 1f, false, Red);
            girl.stopAt = 40f;
            game.ShowPicture(4, 0f, stage);
            ((RectTransform)Title("Home", 270f, 90).transform).anchoredPosition = new Vector2(-330f, 270f); // left of the house
            Caption(Loc.T("Her family is waiting at the door. The journey is over."));
            UiKit.Button(root, Loc.T("Main menu"), Bottom, new Vector2(0f, 62f), new Vector2(320f, 80f), true, () => Open(Page.Main));
        }
    }
}
