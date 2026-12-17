using System.Collections;
using Eirania.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Eirania.App
{
    /// <summary>
    /// Entry scene controller (Build Index 0). Initializes AppContext and advances to MainMenu.
    /// </summary>
    public sealed class BootstrapLoader : MonoBehaviour
    {
        public bool AutoNavigate = true;

        private IEnumerator Start()
        {
            AppContext ctx = AppContext.EnsureInitialized();

            RectTransform safe = UiFactory.CreateRootCanvas("BootstrapCanvas", EiraniaTheme.CreamCanvas);
            Text title = UiFactory.CreateText(safe, "Title", ctx.L("brand.title"), 88, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.SetAnchors(title.rectTransform, 0.1f, 0.52f, 0.9f, 0.72f);

            Text loading = UiFactory.CreateText(safe, "Loading", ctx.L("bootstrap.loading"), 34, EiraniaTheme.SkyBlueDark, TextAnchor.MiddleCenter, FontStyle.Normal);
            UiFactory.SetAnchors(loading.rectTransform, 0.1f, 0.36f, 0.9f, 0.48f);

            yield return null;
            if (AutoNavigate)
            {
                SceneRouter.GoToMainMenu();
            }
        }
    }
}
