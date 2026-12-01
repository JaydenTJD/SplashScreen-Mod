using MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppSystem.Xml.Linq;
using Il2CppNcp;
using UniverseLib.UI;
using UniverseLib.UI.Panels;
using UnityEngine;
using UnityEngine.UI;
using UniverseLib.UI.Models;
using UniverseLib;

[assembly: MelonInfo(typeof(SplashScreen.Core), "SplashScreen", "1.0.0", "Jayden", null)]
[assembly: MelonGame("Notional Games", "Beltmatic")]

namespace SplashScreen
{
    public class Core : MelonMod
    {
        private MelonPreferences_Category _Category;
        public MelonPreferences_Entry<string> _SaveName;

        public static UIBase UiBase { get; private set; }
        public static ButtonListPanel MainPanel { get; private set; }

        public override void OnEarlyInitializeMelon()
        {
            _Category = MelonPreferences.CreateCategory("SplashScreenSettings", "SplashScreen Settings");

            _SaveName = _Category.CreateEntry(
                identifier: "SaveName",
                default_value: "default",
                display_name: "Save Name",
                description: "The name of the save displayed on the title screen."
            );
        }

        public override void OnInitializeMelon()
        {
            Universe.Init(1f, OnUniverseInitialized, LogHandler, new UniverseLib.Config.UniverseLibConfig()
            {
                Force_Unlock_Mouse = true
            });
        }

        private void OnUniverseInitialized()
        {
            UiBase = UniversalUI.RegisterUI("com.jayden.spashscreen", UiUpdate);
            MainPanel = new ButtonListPanel(UiBase);

            MainPanel.SetActive(false);
        }

        private void UiUpdate()
        {
            if (UniverseLib.Input.InputManager.GetKeyDown(KeyCode.C))
            {
                bool nextState = !MainPanel.Enabled;
                MainPanel.SetActive(nextState);

                if (nextState)
                {
                    MainPanel.RefreshButtons();
                }
            }
        }

        private void LogHandler(string message, LogType logtype)
        {
            LoggerInstance.Msg($"[{logtype}] {message}");
        }

        public static List<string> GetSaveNames()
        {
            List<string> names = ["default"];

            SaveGameMenu menu = UIManager.Instance.MainMenu.Cast<MainMenu>().SaveGameMenu.Cast<SaveGameMenu>();
            menu.UpdateSaves();
            foreach (SaveLoadMenuBase.SaveData game in menu.saveDataList)
            {
                names.Add(game.SaveGame.Name);
            }

            return names;
        }

        public void OnButtonClicked(string buttonLabel)
        {
            _SaveName.Value = buttonLabel;
            MainPanel.SetActive(false);

            LoggerInstance.Msg($"Save '{buttonLabel}' selected. Please restart the game to apply the changes.");
        }
    }

    public class ButtonListPanel(UIBase owner) : PanelBase(owner)
    {
        public override string Name => "Save Selector";
        public override int MinWidth => 300;
        public override int MinHeight => 500;
        public override Vector2 DefaultAnchorMin => new(0.4f, 0.3f);
        public override Vector2 DefaultAnchorMax => new(0.6f, 0.7f);
        public override bool CanDragAndResize => true;

        private GameObject _scrollContent;
        private readonly List<GameObject> _spawnedButtons = [];

        protected override void ConstructPanelContent()
        {
            GameObject scrollObj = UIFactory.CreateScrollView(
                ContentRoot, 
                "ButtonScrollView", 
                out _scrollContent, 
                out _, 
                new Color(0.12f, 0.12f, 0.12f, 1f)
            );

            UIFactory.SetLayoutElement(scrollObj, flexibleWidth: 9999, flexibleHeight: 9999);

            VerticalLayoutGroup contentLayout = _scrollContent.GetComponent<VerticalLayoutGroup>();
            if (contentLayout != null)
            {
                contentLayout.spacing = 6;
                contentLayout.padding = new RectOffset
                {
                    left = 8, 
                    right = 8, 
                    top = 8, 
                    bottom = 8 
                };
                contentLayout.childForceExpandWidth = true;
                contentLayout.childForceExpandHeight = false;
            }

            RefreshButtons();
        }

        public void RefreshButtons()
        {
            foreach (GameObject btn in _spawnedButtons)
            {
                if (btn != null)
                {
                    UnityEngine.Object.Destroy(btn);
                }
            }
            _spawnedButtons.Clear();

            List<string> labels = Core.GetSaveNames();

            foreach (string label in labels)
            {
                string currentLabel = label;

                ButtonRef button = UIFactory.CreateButton(
                    _scrollContent,
                    $"Btn_{currentLabel}",
                    currentLabel,
                    new Color(0.22f, 0.22f, 0.25f, 1f)
                );

                UIFactory.SetLayoutElement(button.Component.gameObject, minHeight: 35, flexibleWidth: 9999);

                button.OnClick += () => Melon<Core>.Instance.OnButtonClicked(currentLabel);

                _spawnedButtons.Add(button.Component.gameObject);
            }
        }
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.LoadGame), [typeof(XElement), typeof(bool)])]
    public static class Patch_GameManager_LoadGame
    {
        private static bool done = false;
        public static bool Prefix(XElement root, bool isDemo, ref bool __result)
        {
            if (isDemo && !done && Melon<Core>.Instance._SaveName.Value != "default")
            {
                done = true;
                SaveManager saveManager = GameManager.Instance.SaveManager.Cast<SaveManager>();
                foreach (SaveGame game in saveManager.ReadSaves(saveManager.savePath))
                {
                    if (game.Name == Melon<Core>.Instance._SaveName.Value)
                    {
                        saveManager.Load(game.Cast<ISaveGame>(), out root);
                        GameManager.Instance.LoadGame(root, true);
                        __result = true;
                        return false;
                    }
                }

                done = false;
            }
            return true;
        }
    }
}
