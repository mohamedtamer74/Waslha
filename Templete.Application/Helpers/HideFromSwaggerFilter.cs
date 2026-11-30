using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Reflection;

namespace Templete.Application.Helpers
{
    public class HideActionsFromSwaggerFilter : IDocumentFilter
    {
        public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
        {
            foreach (var apiDescription in context.ApiDescriptions)
            {
                var controllerActionDescriptor = apiDescription.ActionDescriptor as ControllerActionDescriptor;
                if (controllerActionDescriptor == null)
                {
                    continue;
                }

                var controllerType = controllerActionDescriptor.ControllerTypeInfo.AsType();
                var hideAttr = controllerType.GetCustomAttribute<HideFromSwaggerAttribute>();
                if (hideAttr != null)
                {
                    var actionName = controllerActionDescriptor.ActionName;
                    if (hideAttr.ActionsToHide.Contains(actionName))
                    {
                        var route = "/" + apiDescription.RelativePath.TrimEnd('?').TrimEnd('/');
                        swaggerDoc.Paths.Remove(route);
                    }
                }
            }
        }
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class HideFromSwaggerAttribute : Attribute
    {
        public List<string> ActionsToHide { get; }

        public HideFromSwaggerAttribute(params string[] actionsToHide)
        {
            ActionsToHide = actionsToHide.ToList();
        }
    }
}
