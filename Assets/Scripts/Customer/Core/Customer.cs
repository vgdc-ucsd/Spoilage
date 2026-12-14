using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class Customer : MonoBehaviour
{
    public CustomerData customerData;

    public GameObject customerObject;
    public CustomerMovement Movement => _movement;
    public CustomerDialogue Dialogue => _dialogue;

    private CustomerDialogue _dialogue;
    private float _patience;
    private bool _timerActive;
    private bool _served;
    private bool _playedPatienceHalf;
    private bool _playedPatienceAlmostDone;
    private bool _playedPatienceEnd;
    [SerializeField] private CustomerMovement _movement;
    [SerializeField] private TimerUI _patienceTimer;

    private const string DEFAULT_TENDRILS_PATH =
        "Art/Customers/Spoilage/Fully Spoiled/spoilageSymptoms_fullySpoiled_tendrils_spritesheet";

    private const float MAX_PATIENCE = 30f;
    private const float PATIENCE_HALF = 0.5f;
    private const float PATIENCE_ALMOST_DONE = 0.2f;

    [ContextMenu("Initialize Customer")]
    public void InitializeCustomer()
    {
        EnablePatienceTimer(false);

        if (customerData == null)
        {
            customerData = CustomerManager.Instance.GenerateCustomerData();
        }
        for (int i = 0; i < customerData.sprites.Length; i++)
        {
            Transform currTransform;
            switch ((CustomerData.Indexes)i)
            {
                case CustomerData.Indexes.MOUTH_OPEN:
                case CustomerData.Indexes.MOUTH_CLOSED:
                case CustomerData.Indexes.MOUTH_DISGUST:
                case CustomerData.Indexes.MOUTH_ANGER:
                case CustomerData.Indexes.EYES_OPEN:
                case CustomerData.Indexes.EYES_CLOSED:
                case CustomerData.Indexes.EYES_DISGUST:
                case CustomerData.Indexes.EYES_ANGER:
                case CustomerData.Indexes.EYES_WIDENING:
                    currTransform = transform.Find("Sprites/FACIAL_FEATURES/" + ((CustomerData.Indexes)i).ToString());
                    break;
                default:
                    currTransform = transform.Find("Sprites/" + ((CustomerData.Indexes)i).ToString());
                    break;
            }
            if (currTransform != null && currTransform.TryGetComponent(out Image image))
            {
                image.sprite = customerData.sprites[i];
                image.enabled = image.sprite != null;
                image.SetNativeSize();
            }
        }

        ApplySpoilageStage();

        SetAnchoredPosition("Sprites/FACIAL_FEATURES", customerData.faceOffset);
        SetAnchoredPosition("Sprites/FACIAL_FEATURES/MOUTH_OPEN", customerData.mouthOffset);
        SetAnchoredPosition("Sprites/FACIAL_FEATURES/MOUTH_CLOSED", customerData.mouthOffset);
        SetAnchoredPosition("Sprites/FACIAL_FEATURES/MOUTH_DISGUST", customerData.mouthOffset);
        SetAnchoredPosition("Sprites/FACIAL_FEATURES/MOUTH_ANGER", customerData.mouthOffset);
        SetAnchoredPosition("Sprites/FACIAL_FEATURES/EYES_OPEN", customerData.eyesOffset);
        SetAnchoredPosition("Sprites/FACIAL_FEATURES/EYES_CLOSED", customerData.eyesOffset);
        SetAnchoredPosition("Sprites/FACIAL_FEATURES/EYES_DISGUST", customerData.eyesOffset);
        SetAnchoredPosition("Sprites/FACIAL_FEATURES/EYES_ANGER", customerData.eyesOffset);
        SetAnchoredPosition("Sprites/FACIAL_FEATURES/EYES_WIDENING", customerData.eyesOffset);
        SetAnchoredPosition("Sprites/SPOILAGE", customerData.faceOffset);
    }

    private void ApplySpoilageStage()
    {
        switch (customerData.spoilage)
        {
            case CustomerData.Spoilage.STAGE_I:
                ApplyStageISymptom();
                break;
            case CustomerData.Spoilage.STAGE_II:
                ClearSymptom();
                ApplyStageIIEffect();
                break;
            default:
                ClearSymptom();
                break;
        }
    }

    private void ApplyStageISymptom()
    {
        if (customerData.spoilageSymptom == null)
        {
            customerData.spoilageSymptom = CustomerManager.GenerateSymptom();
        }
        customerData.spoilageSymptom.AssignCustomer(gameObject);
        customerData.spoilageSymptom.Register();
    }

    private void ApplyStageIIEffect()
    {
        Sprite tendril1 = customerData.sprites[(int) CustomerData.Indexes.TENDRILS_1];
        Sprite tendril2 = customerData.sprites[(int) CustomerData.Indexes.TENDRILS_2];

        if (tendril1 == null || tendril2 == null)
        {
            Sprite[] defaultTendrils = Resources.LoadAll<Sprite>(DEFAULT_TENDRILS_PATH);
            if (defaultTendrils.Length >= 2)
            {
                tendril1 = defaultTendrils[0];
                tendril2 = defaultTendrils[1];
            }
        }

        SetSprite(gameObject, "Sprites/SPOILAGE/SPOILAGE_BACK_1", tendril1);
        SetSprite(gameObject, "Sprites/SPOILAGE/SPOILAGE_BACK_2", tendril2);
        GetComponent<CustomerAnimation>().StartSpoilageAnim();
    }

    private void ClearSymptom()
    {
        if (customerData.spoilageSymptom != null)
        {
            customerData.spoilageSymptom.DeleteSymptom();
        }
        customerData.spoilageSymptom = null;
    }

    public static void SetSprite(GameObject root, string path, Sprite sprite)
    {
        if (root == null) return;

        Transform slot = root.transform.Find(path);
        Image image = slot == null ? null : slot.GetComponent<Image>();
        if (image == null) return;

        image.sprite = sprite;
        image.enabled = sprite != null;
        image.SetNativeSize();
    }

    private void SetAnchoredPosition(string path, Vector3 position)
    {
        RectTransform rectTransform = transform.Find(path) as RectTransform;
        if (rectTransform == null) return;

        rectTransform.anchoredPosition = (Vector2)position;
    }

    private void DecreasePatience(float dt)
    {
        _patience -= dt;
        float maxPatience = HandleMaxPatienceUpgrade();
        float progress = _patience / maxPatience;
        _patienceTimer.SetProgress(progress);

        if (!_playedPatienceHalf && progress <= PATIENCE_HALF)
        {
            _playedPatienceHalf = true;
            AudioManager.Instance.PlaySFX("PatienceHalf");
        }
        if (!_playedPatienceAlmostDone && progress <= PATIENCE_ALMOST_DONE)
        {
            _playedPatienceAlmostDone = true;
            AudioManager.Instance.PlaySFX("PatienceAlmostDone");
        }

        if (_patience <= 0)
        {
            if (!_playedPatienceEnd)
            {
                _playedPatienceEnd = true;
                AudioManager.Instance.PlaySFX("PatienceEnd");
            }
            CookingManager.Instance.OrderFailed();
        }
    }

    public void SetDialogue(CustomerDialogue dialogue)
    {
        _dialogue = dialogue;
    }

    public void MarkServed()
    {
        _served = true;
        EnablePatienceTimer(false);
    }

    public void EnablePatienceTimer(bool active)
    {
        if (active && _served) return;

        float maxPatience = HandleMaxPatienceUpgrade();
        if (active)
        {
            _patience = maxPatience;
            _playedPatienceHalf = false;
            _playedPatienceAlmostDone = false;
            _playedPatienceEnd = false;
            AudioManager.Instance.PlaySFX("PatienceStart");
        }
        _timerActive = active;
        _patienceTimer.Show(active);
    }

    private void OnDestroy()
    {
        if (customerData != null && customerData.spoilageSymptom != null)
        {
            customerData.spoilageSymptom.Unregister();
        }
    }

    void Update()
    {
        if (_timerActive)
        {
            DecreasePatience(Time.deltaTime);
        }
    }

    private float HandleMaxPatienceUpgrade()
    {
        return ProgressionManager.Instance.Purchased.Contains(UpgradeID.Distraction)
                ? MAX_PATIENCE * 1.25f
                : MAX_PATIENCE;
    }

    // returns the list of all DialogueItemData marked as "gives".
    public List<DialogueItemData> GivesItem()
    {
        if (_dialogue == null) return null;
        return _dialogue.Items?.FindAll(item => item.Stage == "gives");
    }

    // returns the corresponding DialogueItemData if the customer wants the item, or null if they don't.
    public DialogueItemData WantsItem(string itemID)
    {
        if (_dialogue == null) return null;
        return _dialogue.Items?.Find(item => item.ID == itemID && item.Stage == "wants");
    }
}
