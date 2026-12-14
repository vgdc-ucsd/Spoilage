using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RestaurantBackground : MonoBehaviour
{
    [SerializeField] private Image _restaurant;
    [SerializeField] private Sprite _stage0;
    [SerializeField] private Sprite _stage1;
    [SerializeField] private Sprite _stage2;
    [SerializeField] private Sprite _stage3;

    void Start()
    {
        Refresh();
    }

    public void Refresh()
    {
        HashSet<UpgradeID> unlocked = ProgressionManager.Instance.Unlocked;
        Sprite sprite = _stage0;

        if (unlocked.Contains(UpgradeID.Restaurant3))
            sprite = _stage3;
        else if (unlocked.Contains(UpgradeID.Restaurant2))
            sprite = _stage2;
        else if (unlocked.Contains(UpgradeID.Restaurant1))
            sprite = _stage1;

        if (sprite != null)
            _restaurant.sprite = sprite;
    }
}
