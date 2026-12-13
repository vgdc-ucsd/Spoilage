using UnityEngine;

public class AutomaticStation : Station
{
    public override PlaceableUI UI => _ui;
    public override StationUI StationUI => _ui;
    private float _timer = 0f;
    private AutomaticStationUI _ui;
    private const float BASE_COOK_TIME = 5f;
    private IngredientData _lastCookedData;
    private int _repeatRecipeStreak;
    private int _differentRecipeStreak;
    private float _lastUsedTime; // Holds the time which the station was last used. This is important for the 'HotterGrill' upgrade

    public AutomaticStation(StationData data, AutomaticStationUI ui)
    {
        _ui = ui;
        _ui.SetStation(this);
        Data = data;
    }

    public override void Process(float dt)
    {
        if (_ingredients.Count == 0 || _slop) return;
        if (_overcook && !Data.Overcook) return;
        if (_overcook && _cookedFood != null && _cookedFood.IsOvercooked) return;

        _timer += dt;
        
        float cookTime = HandleCookingSpeedUpgrades();

        if (_timer < cookTime && !_overcook)
        {
            if (SaveManager.Instance.Player.DayData.RemainingInstantStationUses > 0)
            {
                SaveManager.Instance.Player.DayData.RemainingInstantStationUses--;
                _timer = cookTime;
            }
        }

        if (_timer >= cookTime)
        {
            if (!_overcook)
            {    
                Cook(HandleQualityUpgrades());
                PlayStationSFX(StationSound.Done);
                
                if (_cookedFood.Data == _lastCookedData)
                {
                    _repeatRecipeStreak++;
                    _differentRecipeStreak = 0;                    
                }
                else
                {
                    _repeatRecipeStreak = 0;
                    _differentRecipeStreak = Mathf.Clamp(_differentRecipeStreak + 1, 0, 4);
                }

                _lastCookedData = _cookedFood.Data;
                _lastUsedTime = Time.time;
                _overcook = true;
                _timer = 0f;

                if (!Data.Overcook)
                {
                    _ui.ShowTimer(false);
                    return;
                }
            }
            else
            {
                _cookedFood.SetOvercooked(true);
                _ui.SetTimer(1f, true);
                _ui.ShowTimer(false);
                return;
            }
        }

        float progress = Mathf.Clamp01(_timer / cookTime);
        _ui.SetTimer(progress, _overcook);
    }

    public override void Place(Placeable placeable)
    {
        if (placeable is not Food food) return;

        _ui.AddIngredient(food);
        _timer = 0f;
        _overcook = false;

        if (Data.StationCategory == StationCategory.Grill || Data.StationCategory == StationCategory.Pot)
        {
            SpoilageTriggerManager.Trigger(SpoilageCategory.TEMPERATURE);
        }
        if (Data.StationCategory == StationCategory.Blender)
        {
            SpoilageTriggerManager.Trigger(SpoilageCategory.DISTRESS);
        }

        if (_ingredients.Count == 0 
            && _cookedFood == null 
            && CookingManager.Instance.IsSlop(food)
        ) {
            FoodState = FoodState.Prepared;
            _cookedFood = food;
            _ui.ShowTimer(false);
        }
        else
        {
            _ingredients.Add(food);
            PlayStationSFX(StationSound.Close);
            PlayStationSFX(StationSound.Start);
            _ui.ShowTimer(true);
            if (_cookedFood != null) _ingredients.Add(_cookedFood);
            _cookedFood = null;
            FoodState = FoodState.Preparing;
        }
    }

    public override void Remove()
    {
        base.Remove();
        PlayStationSFX(StationSound.Remove);
        _timer = 0;
        _ui.Empty();
        _ui.ShowTimer(false);
    }

    public override void Cook(float bonusQuality)
    {
        base.Cook(bonusQuality);
        if (_slop) _ui.ShowTimer(false);
    }

    private float HandleCookingSpeedUpgrades()
    {
        switch (Data.StationCategory)
        {
            case StationCategory.Grill:
                float cookTime = BASE_COOK_TIME;
                if (ProgressionManager.Instance.Purchased.Contains(UpgradeID.GrillSpeed))
                    cookTime *= 0.75f;
                
                if (ProgressionManager.Instance.Purchased.Contains(UpgradeID.HotterGrill) && Time.time > 10f && Time.time - _lastUsedTime <= 10f)
                    cookTime *= 0.75f;
                
                return cookTime;
            case StationCategory.Pot:
                if (ProgressionManager.Instance.Purchased.Contains(UpgradeID.PotSpeed))
                    return BASE_COOK_TIME * 0.75f;
                break;
            case StationCategory.Oven:
                cookTime = BASE_COOK_TIME;
                if (ProgressionManager.Instance.Purchased.Contains(UpgradeID.OvenSpeed))
                    cookTime *= 0.75f;

                if (ProgressionManager.Instance.Purchased.Contains(UpgradeID.Preheat))
                    cookTime *= 0.75f;

                return cookTime;
            case StationCategory.CuttingBoard:
                if (ProgressionManager.Instance.Purchased.Contains(UpgradeID.CuttingBoardSpeed))
                {
                    if (IsRepeatRecipe())
                        return BASE_COOK_TIME * Mathf.Max(0.5f, 1f - (_repeatRecipeStreak * 0.1f));
                }
                break;
            default:
                break;
        }

        return BASE_COOK_TIME;
    }

    private bool IsRepeatRecipe()
    {
        return _lastCookedData != null
            && RecipeManager.Instance.LookupResult(_ingredients, this) == _lastCookedData;
    }

    private float HandleQualityUpgrades()
    {
        switch (Data.StationCategory)
        {
            case StationCategory.Grill:
                if (ProgressionManager.Instance.Purchased.Contains(UpgradeID.GrillQuality))
                {
                    if (IsRepeatRecipe())
                        return 5f * _repeatRecipeStreak;
                }
                break;
            case StationCategory.Pot:
                if (ProgressionManager.Instance.Purchased.Contains(UpgradeID.PotQuality))
                {
                    return 10f * (_differentRecipeStreak / 4f);
                }

                if (ProgressionManager.Instance.Purchased.Contains(UpgradeID.PotQuality2))
                {
                    foreach (Food ingredient in _ingredients)
                    {
                        ingredient.QualityPercent += 50f;
                    }
                }
                break;
            default:
                break;
        }

        return 0f;
    }
}
