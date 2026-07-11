using System.Collections;
using UnityEngine;

namespace WallAlert.Runtime
{
    internal class WallAlertCirclePresenter : MonoBehaviour
    {
        private static WallAlertCirclePresenter _instance;

        private GameObject _leftCircle;
        private GameObject _rightCircle;
        private Coroutine _hideCoroutine;

        public static void Show()
        {
            if (_instance == null)
            {
                var host = new GameObject("WallAlertCirclePresenter");
                _instance = host.AddComponent<WallAlertCirclePresenter>();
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

        private void CreateCircles()
        {
            _leftCircle = CreateCircle("WallAlertLeftCircle", new Vector3(-3.2f, 1.6f, 7f));
            _rightCircle = CreateCircle("WallAlertRightCircle", new Vector3(3.2f, 1.6f, 7f));
        }

        private static GameObject CreateCircle(string name, Vector3 position)
        {
            var circle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            circle.name = name;
            circle.transform.position = position;
            circle.transform.rotation = Quaternion.identity;
            circle.transform.localScale = Vector3.one * 0.45f;

            var renderer = circle.GetComponent<Renderer>();
            if (renderer != null)
            {
                var shader = Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");
                var material = new Material(shader);
                material.color = new Color(1f, 0f, 0f, 1f);
                renderer.material = material;
            }

            circle.SetActive(false);
            return circle;
        }

        private void ShowAlert()
        {
            if (_leftCircle == null || _rightCircle == null)
            {
                CreateCircles();
            }

            if (_leftCircle == null || _rightCircle == null)
            {
                return;
            }

            _leftCircle.SetActive(true);
            _rightCircle.SetActive(true);

            if (_hideCoroutine != null)
            {
                StopCoroutine(_hideCoroutine);
            }

            _hideCoroutine = StartCoroutine(HideAfterDelay());
        }

        private IEnumerator HideAfterDelay()
        {
            yield return new WaitForSeconds(0.75f);

            if (_leftCircle != null)
            {
                _leftCircle.SetActive(false);
            }

            if (_rightCircle != null)
            {
                _rightCircle.SetActive(false);
            }
        }
    }
}
