using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class StartSign : MonoBehaviour
{
    [SerializeField] private Image _startSignImage;
    [SerializeField] private Sprite[] _signSprites;
    [SerializeField] private float _flipSignAnimTime = 0.25f;

    [SerializeField] private float _swayAngle = 4f;
    [SerializeField] private float _swayPeriod = 4f;
    [SerializeField] private float _swayFadeTime = 1f;

    private bool _locked;
    private bool _flipped;
    private float _swayAmount;
    private float _swayTime;

    private void Update()
    {
        if (_flipped) return;

        float target = _locked ? 0f : 1f;
        _swayAmount = Mathf.MoveTowards(_swayAmount, target, Time.deltaTime / Mathf.Max(_swayFadeTime, 0.01f));
        if (_swayAmount > 0f) _swayTime += Time.deltaTime;

        float z = Mathf.Sin(_swayTime * 2f * Mathf.PI / _swayPeriod) * _swayAngle * _swayAmount;
        _startSignImage.rectTransform.localEulerAngles = new Vector3(0f, 0f, z);
    }

    public void Flip()
    {
        if (_locked || _flipped) return;
        _flipped = true;
        SetupManager.Instance.StartCookingPhase();
        StartCoroutine(UpdateSignSprite());
    }

    public void Lock(bool locked)
    {
        _locked = locked;
    }
    
    private IEnumerator UpdateSignSprite()
    {
        float startZ = _startSignImage.rectTransform.localEulerAngles.z;
        if (startZ > 180f) startZ -= 360f;

        yield return BasicAnimations.Interpolate(
            null,
            (t) =>
            {
                float curve = BasicAnimations.EaseInBack(t);
                _startSignImage.rectTransform.localEulerAngles = Vector3.Lerp(new(0, 0, startZ), new(0, 90f, 0), curve);
            },
            () => {

            },
            _flipSignAnimTime / 2f
        );

        yield return BasicAnimations.Interpolate(
            () => _startSignImage.sprite = _signSprites[(int)SetupManager.Instance.CurrentPhase],
            (t) =>
            {
                float curve = BasicAnimations.EaseOutBack(t);
                _startSignImage.rectTransform.localEulerAngles = Vector3.Lerp(new(0, 90f, 0), new(0, 0, 0), curve);
            },
            null,
            _flipSignAnimTime / 2f
        );

        Vector3 _initSignPos = _startSignImage.rectTransform.localPosition;
        Vector3 _targetSignPos = new(_startSignImage.rectTransform.localPosition.x, _startSignImage.rectTransform.localPosition.y + _startSignImage.rectTransform.sizeDelta.y);

        yield return BasicAnimations.Interpolate(
            null,
            (t) =>
            {
                float curve = BasicAnimations.EaseInBack(t);
                _startSignImage.rectTransform.localPosition = Vector3.Lerp(
                    _initSignPos, 
                    _targetSignPos,
                    curve
                );
            },
            () => _startSignImage.gameObject.SetActive(false),
            _flipSignAnimTime
        );
    }
}
