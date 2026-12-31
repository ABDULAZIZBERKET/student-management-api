using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace StudentApi.Authorization
{
    public class StudentOwnerOrAdminHandler: AuthorizationHandler<StudentOwnerOrAdminRequirment,int>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context,
            StudentOwnerOrAdminRequirment requirment,
            int StudentID)
        {
            if (context.User.IsInRole("Admin"))
            {
                context.Succeed(requirment);
                return Task.CompletedTask;
            }
            var Userid = context.User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (int.TryParse(Userid, out int authenticatedStudentId) && authenticatedStudentId == StudentID)
            {
                context.Succeed(requirment);
            }
            return Task.CompletedTask;
        }
    }
}
