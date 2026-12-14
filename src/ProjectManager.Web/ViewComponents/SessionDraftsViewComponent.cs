using Microsoft.AspNetCore.Mvc;
using ProjectManager.Web.Services;

namespace ProjectManager.Web.ViewComponents;

/// <summary>Індикатор у навігаційній панелі: незбережені чернетки форм, що зберігаються в сесії.</summary>
public class SessionDraftsViewComponent : ViewComponent
{
    private readonly IFormDraftService _drafts;

    public SessionDraftsViewComponent(IFormDraftService drafts)
    {
        _drafts = drafts;
    }

    public IViewComponentResult Invoke() => View(_drafts.GetModifiedDrafts());
}
