using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum GamePhase
{
    Setup,
    Cooking,
    Discussion
}

public class SetupManager : Singleton<SetupManager>
{
    public GamePhase CurrentPhase { get; private set; } = GamePhase.Setup;
    public bool TimeLimitReached => _timeLimitReached;

    [SerializeField] private RecipeBook _recipeBook;
    [SerializeField] private CallBell _callBell;
    [SerializeField] private StartSign _startSign;
    [SerializeField] private DayTimer _dayTimer;
    [SerializeField] private StationUnlockPopup _stationUnlockPopup;
    [SerializeField] private PlatingTileUI _platingTile;
    [SerializeField] private List<SpawnerTileUI> _spawnerTiles;
    [SerializeField] private List<KitchenTileUI> _defaultTiles;
    [SerializeField] private List<KitchenTileUI> _upgrade1Tiles;
    [SerializeField] private List<KitchenTileUI> _upgrade2Tiles;
    [SerializeField] private List<KitchenTileUI> _upgrade3Tiles;
    [SerializeField] private GameObject _cheeseSpawner;
    [SerializeField] private GameObject _meatSpawner;
    [SerializeField] private GameObject _veggieSpawner;
    [SerializeField] private GameObject _sauceSpawner;
    [SerializeField] private GameObject _potatoSpawner;
    private List<TileUI> _allTiles;
    private List<KitchenTile> _kitchenTiles;
    private bool _timeLimitReached;

    void Start()
    {
        SaveManager.OnPlayerLoad(() => Init());
    }

    private void Init()
    {
        CurrentPhase = GamePhase.Discussion;
        AudioManager.Instance.PlayMusicEntry("KitchenLayout");
        GuardManager.Instance.Init();
        _recipeBook.Init(ProgressionManager.Instance.RecipesUnlocked);
        _stationUnlockPopup.gameObject.SetActive(false);
        _timeLimitReached = false;

        _potatoSpawner.SetActive(ProgressionManager.Instance.Purchased.Contains(UpgradeID.Potatoes));
        _cheeseSpawner.SetActive(ProgressionManager.Instance.Purchased.Contains(UpgradeID.Cheese));
        _meatSpawner.SetActive(ProgressionManager.Instance.Purchased.Contains(UpgradeID.Meat));
        _sauceSpawner.SetActive(ProgressionManager.Instance.Purchased.Contains(UpgradeID.Sauce));
        _veggieSpawner.SetActive(ProgressionManager.Instance.Purchased.Contains(UpgradeID.RootVeggies));

        _allTiles = new List<TileUI>();
        List<KitchenTileUI> kitchenTileUIs = new List<KitchenTileUI>();

        kitchenTileUIs.AddRange(_defaultTiles);
        kitchenTileUIs.AddRange(_upgrade1Tiles);
        kitchenTileUIs.AddRange(_upgrade2Tiles);
        kitchenTileUIs.AddRange(_upgrade3Tiles);
        
        _allTiles.Add(_platingTile);
        _allTiles.AddRange(kitchenTileUIs);
        _allTiles.AddRange(_spawnerTiles);

        GuardManager.Instance.Lock(true);
        _callBell.Lock(true);
        _startSign.Lock(true);
        LockTiles(_allTiles, true);

        _platingTile.Init();

        PlayerData player = SaveManager.Instance.Player; 
        bool emptySave = player.KitchenStations.Count == 0 || player.KitchenItems.Count == 0;
        for (int i = 0; i < kitchenTileUIs.Count; i++)
        {
            KitchenTileUI ui = kitchenTileUIs[i];
            if (emptySave) ui.Init(null, null);
            else
            {
                StationData stationData = StationLookup.Instance.NameToData(player.KitchenStations[i]);
                Station station = stationData == null ? null : StationFactory.Instance.CreateStation(stationData, ui.transform);
                Item item = null;
                if (station == null && i < player.KitchenItems.Count && !string.IsNullOrEmpty(player.KitchenItems[i]))
                {
                    ItemData itemData = ItemManager.Instance.FindItem(player.KitchenItems[i]);
                    if (itemData != null)
                    {
                        item = new Item(itemData);
                        item.SetUI(PlaceableUIFactory.Instance.Generate(itemData, ui.transform));
                    }
                }
                ui.Init(station, item);
            }
        }

        foreach (SpawnerTileUI ui in _spawnerTiles)
        {
            ui.Init();
        }

        _kitchenTiles = kitchenTileUIs.Select(ui => ui.KitchenTile).ToList();
        List<ITemporalTile> temporalTiles = new List<ITemporalTile>();
        temporalTiles.AddRange(_kitchenTiles);
        temporalTiles.Add(_platingTile.PlatingTile);
        CookingManager.Instance.SetTiles(temporalTiles, _platingTile.PlatingTile);        

        CustomerLineManager.Instance.GenerateQueues();
        CustomerLineManager.Instance.SetTime(TimeOfDay.Beginning);
        CustomerLineManager.Instance.Advance();
    }

    public void StartSetupPhase()
    {
        CurrentPhase = GamePhase.Setup;        
        ShowStationPopup();
        LockTiles(_spawnerTiles, true);
        LockKitchenTiles(false); 
    }

    private void ShowStationPopup()
    {
        string pendingStation = SaveManager.Instance.Player.PendingStation;
        if (!string.IsNullOrEmpty(pendingStation)) 
        {
            _startSign.Lock(true);
            _stationUnlockPopup.Show(StationLookup.Instance.NameToData(pendingStation));
            SaveManager.Instance.Player.PendingStation = "";
        }
        else
        {
            _startSign.Lock(false);
        }
    }

    public void StartCookingPhase()
    {
        CurrentPhase = GamePhase.Cooking;
        _dayTimer.StartTimer();
        _callBell.Lock(false);
        _platingTile.Lock(false);
        LockTiles(_spawnerTiles, false);
        GuardManager.Instance.Lock(false);
        AudioManager.Instance.PlayMusicEntry("Cozy");
        CustomerLineManager.Instance.SetTime(TimeOfDay.Middle);
        CustomerLineManager.Instance.Advance();
    }

    public void EndCookingPhase()
    {
        CurrentPhase = GamePhase.Discussion;    
        _dayTimer.StopTimer();
        _callBell.Lock(true);
        LockTiles(_allTiles, true);
        GuardManager.Instance.Lock(true);
        CustomerLineManager.Instance.SetTime(TimeOfDay.End);
        CustomerLineManager.Instance.Advance();
    }

    public void SetAllStationsPlaced()
    {
        _startSign.Lock(false);
    }

    public void SetTimeLimitReached()
    {
        _timeLimitReached = true;
    }

    public void FinishDay()
    {
        SaveLayout();
        GameManager.Instance.Load(GameScene.SUMMARY);
    }

    private void SaveLayout()
    {
        List<string> kitchenStations = new List<string>();
        List<string> kitchenItems = new List<string>();

        for (int i = 0; i < _kitchenTiles.Count; i++)
        {
            Placeable placeable = _kitchenTiles[i].Placeable;
            string stationStr = "";
            string itemStr = "";

            if (placeable is Station station)
            {
                stationStr = station.Data.Name;
            }
            else if (placeable is Item item)
            {
                itemStr = item.Data.ID;
            }

            kitchenStations.Add(stationStr);
            kitchenItems.Add(itemStr);
        }

        SaveManager.Instance.Player.KitchenStations = kitchenStations;
        SaveManager.Instance.Player.KitchenItems = kitchenItems;
    }

    public void LockKitchenTiles(bool locked)
    {
        LockTiles(_defaultTiles, locked);
        LockTiles(_upgrade1Tiles, locked || !ProgressionManager.Instance.Unlocked.Contains(UpgradeID.Restaurant1));
        LockTiles(_upgrade2Tiles, locked || !ProgressionManager.Instance.Unlocked.Contains(UpgradeID.Restaurant2));
        LockTiles(_upgrade3Tiles, locked || !ProgressionManager.Instance.Unlocked.Contains(UpgradeID.Restaurant3));  
    }

    private void LockTiles(IEnumerable<TileUI> tiles, bool locked)
    {
        foreach (TileUI tile in tiles)
        {
            tile.Lock(locked);
        }
    }
}