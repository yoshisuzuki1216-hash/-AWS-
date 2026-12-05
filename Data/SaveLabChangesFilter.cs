using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

// MVC の正常な POST アクション後に CloudStore の変更を保存する。
public sealed class SaveLabChangesFilter(CloudStore store):IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context) { }
    public void OnActionExecuted(ActionExecutedContext context)
    {
        // POST で行った変更をまとめて保存する。検証エラーで終了した操作の途中経過は保存しない。
        if(!HttpMethods.IsPost(context.HttpContext.Request.Method) || context.Exception!=null || context.Canceled ||
            context.Result is IStatusCodeActionResult {StatusCode: >=400})return;
        try {store.Save();}
        // 一意性・外部キーなどの SQLite 制約違反は競合として返す。
        catch(DbUpdateException ex) when(ex.InnerException is SqliteException {SqliteErrorCode:19}){
            context.Result=new ConflictObjectResult("Resource conflict. Refresh the console and check addresses and resource associations.");
        }
    }
}
