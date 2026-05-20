using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewComponents;

namespace Trafera.Templates.Connector.ApiService.Dashboard.Pages.Shared.Components.VueInject;

public class VueInjectViewComponent : ViewComponent
{
    public IViewComponentResult Invoke()
    {
        return View("/Dashboard/Pages/Shared/Components/VueInject/Default.cshtml");
    }
}
