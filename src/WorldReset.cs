using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sailwind.ReturnToMenu
{
    internal static class WorldReset
    {
        internal static readonly FieldInfo StartPage=AccessTools.Field(typeof(StartMenu),"startUI");
        internal static readonly FieldInfo SettingsPage=AccessTools.Field(typeof(StartMenu),"settingsUI");
        internal static readonly FieldInfo Quit=AccessTools.Field(typeof(StartMenu),"quitButtonInSettings");
        internal static readonly FieldInfo Animations=AccessTools.Field(typeof(StartMenu),"animsPlaying");
        private static readonly FieldInfo RecoveryPorts=AccessTools.Field(typeof(Recovery),"ports");
        private static readonly FieldInfo RecoveredBoat=AccessTools.Field(typeof(Recovery),"boatRecovered");
        private static readonly FieldInfo Day=AccessTools.Field(typeof(Sun),"OnNewDay");
        private static readonly FieldInfo CurrencySwitching=AccessTools.Field(typeof(CurrencySwitchButton),"switching");
        private static readonly FieldInfo CurrencyAnimation=AccessTools.Field(typeof(CurrencySwitchButton),"currentAnimTime");
        private static readonly FieldInfo CurrencyZoom=AccessTools.Field(typeof(CurrencySwitchButton),"zoomed");
        private static readonly FieldInfo BedExit=typeof(GameState).GetField("justGotOutOfBed",
            BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        internal static bool HasRequiredFields =>
            NativeFields.CompatibleBedExit(BedExit) &&
            StartPage?.FieldType==typeof(GameObject) && SettingsPage?.FieldType==typeof(GameObject) &&
            Quit?.FieldType==typeof(GameObject) && Animations?.FieldType==typeof(int) &&
            RecoveryPorts!=null && RecoveryPorts.IsStatic && typeof(IList).IsAssignableFrom(RecoveryPorts.FieldType) &&
            NativeFields.WritableStatic<bool>(RecoveredBoat) &&
            Day!=null && Day.IsStatic && !Day.IsInitOnly && typeof(Delegate).IsAssignableFrom(Day.FieldType) &&
            NativeFields.WritableStatic<bool>(CurrencySwitching) && NativeFields.WritableStatic<float>(CurrencyAnimation) &&
            NativeFields.WritableStatic<bool>(CurrencyZoom);

        internal static bool TitleReady(StartMenu m,StartMenu departed)
        {
            if (!m || ReferenceEquals(m,departed) || !m.gameObject.scene.isLoaded || !StartMenu.menuEnabled ||
                GameState.playing || GameState.currentlyLoading || SaveLoadManager.readyToSave ||
                !GameState.inCursorMenu || (int)Animations.GetValue(m)!=0) return false;
            var page=StartPage.GetValue(m) as GameObject;
            return page && page.activeInHierarchy;
        }
        internal static bool AlreadyUsed(StartMenu m,StartMenu departed)
        {
            if (!m || ReferenceEquals(m,departed) || !m.gameObject.scene.isLoaded) return false;
            // A fast click can take the player off the title before the readiness poll. Accept a
            // confirmed new voyage or a native title subpage, rather than locking future returns.
            if (GameState.playing && !GameState.currentlyLoading && SaveLoadManager.readyToSave) return true;
            if (GameState.playing || !GameState.inCursorMenu || (int)Animations.GetValue(m)!=0) return false;
            var first=StartPage.GetValue(m) as GameObject;
            if(!first || first.activeInHierarchy) return false;
            foreach(string page in new[]{"saveSlotUI","chooseIslandUI","settingsUI","confirmQuitUI"})
            {
                var current=AccessTools.Field(typeof(StartMenu),page)?.GetValue(m) as GameObject;
                if(current && current.activeInHierarchy) return true;
            }
            return false;
        }
        internal static void Load()
        {
            if (!HasRequiredFields || !Application.CanStreamedLevelBeLoaded(0)) throw new InvalidOperationException("The startup scene is unavailable.");
            var oldLoaders=UnityEngine.Object.FindObjectsOfType<IslandHorizon>();
            // Request first: if Unity rejects the load, the running world has not been reset.
            var operation=SceneManager.LoadSceneAsync(0,LoadSceneMode.Single);
            if (operation==null) throw new InvalidOperationException("Unity declined to load the startup scene.");
            SaveLoadManager.readyToSave=false; // Never let an autosave replace the slot with the title.
            foreach (var island in oldLoaders) if (island) island.enabled=false;
            Time.timeScale=1f;
            // Leaving the pause parchment bypasses StartMenu.SettingsToGame().
            Physics.autoSyncTransforms=true; Physics.SyncTransforms();
        }
        internal static void EnterBoot()
        {
            // Called by sceneLoaded for buildIndex 0. Old objects have gone; LoadingScene.Start
            // has not yet instantiated the fresh ocean, its player, listeners or menu.
            SaveLoadManager.readyToSave=false;
            GameState.playing=GameState.justStarted=GameState.justStarted2=GameState.currentlyLoading=false;
            GameState.loadingBoatLocalItems=GameState.changingStartRegion=GameState.recovering=false;
            GameState.loadingScenes=0; GameState.newGameRegion=PortRegion.none;
            GameState.inBed=GameState.currentBoat=GameState.lastBoat=GameState.lastOwnedBoat=null;
            GameState.sleeping=GameState.eyesFullyClosed=GameState.justWokeUp=GameState.sleepingInTavern=GameState.waitingForShift=false;
            NativeFields.ClearBedExit(BedExit);
            GameState.indoors=GameState.onRatlines=GameState.clickedRatlines=GameState.holdingSunCompass=false;
            GameState.hasReadManual=GameState.droppedManual=GameState.shipyardUpdatingOrder=false;
            GameState.inPortMissionList=GameState.wasInSettingsMenu=GameState.loadedCargoIntoCart=GameState.unloadedCargoFromCart=false;
            GameState.rainIntensity=GameState.distanceToLand=GameState.playerGroundedDuration=0f;
            GameState.day=GameState.currentCurrency=0; GameState.playerKnownPrices=null;
            GameState.currentShipyard=null; GameState.lastVisitedPort=null; GameState.currentHouse=null;
            GameState.modData=new Dictionary<string,string>();
            // Neither value is initialized by the next ocean's Start methods.
            PlayerNeeds.alcohol=0f;
            WeatherStorms.totemAttraction=0f;
            GameState.inCursorMenu=true; BoatCamera.on=false;
            MouseLook.ToggleMouseLook(false); // StartMenu.Start restores native cursor/controller handling.
            StartMenu.menuEnabled=StartMenu.islandMenuEnabled=false;
            SaveSlots.activeSlotsCount=0; // SaveSlots.Awake counts occupied slots but never resets the old count.
            PlayerGold.gold=0;
            // Events/coroutines, not fresh-scene Awake, release these native world interaction locks.
            PlayerEmbarkDisembarkTrigger.embarked=false; PlayerEmbarkDisembarkTrigger.timeSinceEmbark=0f;
            CargoStorageUI.loadingCargoMode=false;
            CurrencySwitching.SetValue(null,false); CurrencyAnimation.SetValue(null,0f); CurrencyZoom.SetValue(null,false);
            PlayerSwimming.swimming=PlayerSwimming.inShallowWater=PlayerSwimming.swimmingOnSurface=PlayerSwimming.observerSwimming=false;
            PlayerSwimming.cameraWaterHeight=PlayerSwimming.dive=0f; SwimEffects.isUnderwater=false;
            // Keep legitimately surviving registrations (e.g. another mod uses DontDestroyOnLoad).
            if (Refs.islands!=null) for(int i=0;i<Refs.islands.Length;i++) if (!Refs.islands[i]) Refs.islands[i]=null;
            TraderBoat.traderBoats?.RemoveAll(b=>!b); ShipItemCrate.crates?.Clear(); SaveablePrefab.existingInstanceIds?.Clear();
            FloatingOriginManager.rigidbodySafetyMonitors?.RemoveAll(m=>!m); FloatingOriginManager.shiftingRigidbodies?.RemoveAll(rb=>!rb);
            FloatingOriginManager.ShiftingThisFrame=false; FloatingOriginManager.CurrentShiftVector=Vector3.zero;
            Port.ports=null; CargoCarrier.carriers=null;
            (RecoveryPorts.GetValue(null) as IList)?.Clear();
            RecoveredBoat.SetValue(null,false);
            var handlers=Day.GetValue(null) as Delegate;
            if (handlers!=null)
            {
                var kept=handlers;
                foreach (var d in handlers.GetInvocationList())
                    if (d.Target is CargoCarrier carrier && !carrier) kept=Delegate.Remove(kept,d);
                Day.SetValue(null,kept);
            }
        }
    }
}
