using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace DigitalDefender.Frontend.Helpers
{
    public interface IViewHelper
    {
        string Render<TModel>(string name, TModel model, ITempDataDictionary tempData = null);
    }
}
