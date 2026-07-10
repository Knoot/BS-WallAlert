using System.Collections;
using TMPro;
using UnityEngine;

namespace WallAlert.Runtime
{
    internal class WallAlertPresenter : MonoBehaviour
    {
        private static WallAlertPresenter _instance;

        private TextMeshPro _text;
        private Coroutine _hideCoroutine;

        public static void Show()
        {
            if (_instance == null)
            {
                var host = new GameObject("WallAlertPresenter");
                _instance = host.AddComponent<WallAlertPresenter>();
            }

            _instance.ShowAlert();
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void CreateText()
        {
            var camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            var textObject = new GameObject("WallAlertText");
            textObject.transform.SetParent(camera.transform, false);
            textObject.transform.localPosition = new Vector3(0f, -0.15f, 2.4f);
            textObject.transform.localRotation = Quaternion.identity;
            textObject.transform.localScale = Vector3.one * 0.035f;

            _text = textObject.AddComponent<TextMeshPro>();
            _text.alignment = TextAlignmentOptions.Center;
            _text.color = new Color(1f, 0.15f, 0.05f, 1f);
            _text.fontSize = 18f;
            _text.fontStyle = FontStyles.Bold;
            _text.text = "DUCK";
            _text.gameObject.SetActive(false);
        }

        private void ShowAlert()
        {
            if (_text == null)
            {
                CreateText();
            }

            if (_text == null)
            {
                return;
            }

            _text.gameObject.SetActive(true);

            if (_hideCoroutine != null)
            {
                StopCoroutine(_hideCoroutine);
            }

            _hideCoroutine = StartCoroutine(HideAfterDelay());
        }

        private IEnumerator HideAfterDelay()
        {
            yield return new WaitForSeconds(0.75f);

            if (_text != null)
            {
                _text.gameObject.SetActive(false);
            }
        }
    }
}
