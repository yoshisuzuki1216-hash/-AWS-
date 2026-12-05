using Microsoft.AspNetCore.Mvc;
// 実行中インスタンスへの CLI 入力を受け、結果と次のプロンプトを返す。
public class CliController(CloudStore s,CliService cli,LabDbContext? db=null,AwsCliService? awsCli=null):Controller
{
    [HttpGet] public IActionResult Index(string id){var i=s.Instances.Find(x=>x.Id==id);return i==null?NotFound():i.State=="Running"?View(i):Conflict("Instance is not running.");}
    [HttpPost] public IActionResult Execute(string id,[FromBody] Cmd? body){
        var i=s.Instances.Find(x=>x.Id==id);if(i==null)return NotFound();
        if(i.State!="Running")return Conflict("Instance is not running.");
        if(string.IsNullOrWhiteSpace(body?.Command)||body.Command.Length>4096)return BadRequest("Provide a command of up to 4096 characters.");
        // DB と外部通信のコマンドはここで履歴に残す。それ以外は CliService が記録するため二重に追加しない。
        string output;if(IsAwsCommand(body.Command)){i.History.Add(body.Command.Trim());output=(awsCli??new AwsCliService()).Execute(s,body.Command);}else if(db!=null && DatabaseAccess.Command(db,s,i,body.Command) is {} sql){i.History.Add(body.Command.Trim());output=sql;}else if(body.Command.Trim()=="curl internet.test"){i.History.Add(body.Command.Trim());output=EdgeTraffic.Outbound(s,i);}else output=cli.Execute(i,body.Command);
        return Json(new{output,prompt=$"learner@{i.Name}:{i.Cwd}$"});
    }
    static bool IsAwsCommand(string command){var trimmed=command.TrimStart();return trimmed=="aws"||trimmed.StartsWith("aws ",StringComparison.Ordinal);}
    public record Cmd(string Command);
}
