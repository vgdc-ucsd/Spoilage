using UnityEngine;

public class LeaveShopButton : MonoBehaviour
{
    public void Click()
    {
        AudioManager.Instance.PlaySFX("ButtonClick");
        
        if (ProgressionManager.Instance.Purchased.Contains(UpgradeID.CookingInstant))
        {
            SaveManager.Instance.Player.DayData.RemainingInstantStationUses = 5;
        }

        if (ProgressionManager.Instance.Purchased.Contains(UpgradeID.AutoCuttingBoard))
        {
            if (SaveManager.Instance.Player.KitchenStations.Contains("Cutting Board"))
            {
                int index = SaveManager.Instance.Player.KitchenStations.IndexOf("Cutting Board");
                SaveManager.Instance.Player.KitchenStations[index] = "Slicer";
            }
        }

        if (ProgressionManager.Instance.Purchased.Contains(UpgradeID.AutoBlender))
        {
            if (SaveManager.Instance.Player.KitchenStations.Contains("Blender"))
            {
                int index = SaveManager.Instance.Player.KitchenStations.IndexOf("Blender");
                SaveManager.Instance.Player.KitchenStations[index] = "Food Processor";
            }
        }

        SaveManager.Instance.SaveToNew();
        GameManager.Instance.Load(GameScene.COOKING);
    }
}
