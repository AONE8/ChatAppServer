
using MongoDB.Bson;

namespace ChatAppServer.RouteConstraints;

public class ObjectIdContstraint : IRouteConstraint
{
    public bool Match(HttpContext? httpContext, IRouter? route, string routeKey, RouteValueDictionary values, RouteDirection routeDirection)
    {
        if (!values.ContainsKey(routeKey))
        {
            return false; 
        }

        string? idStr = Convert.ToString(values[routeKey]);

        return ObjectId.TryParse(idStr, out _);
    }
}
