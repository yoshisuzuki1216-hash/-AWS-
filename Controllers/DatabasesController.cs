using Microsoft.AspNetCore.Mvc;
// DB の構成と稼働状態を管理する。SQL 実行と接続可否の判定は DatabaseAccess が担当する。
public record DatabasesPage(CloudStore Store,List<ManagedDatabase> Databases);
public class DatabasesController(LabDbContext db,CloudStore store):Controller
{
    [HttpGet] public IActionResult Index()=>View(new DatabasesPage(store,db.Set<ManagedDatabase>().ToList()));
    [HttpPost] public IActionResult Create(string name,string engine,string subnetId,string securityGroupId){var sub=store.Subnets.Find(x=>x.Id==subnetId);if(!ObjectStorage.ValidName(name)||sub==null||engine is not ("MySQL" or "PostgreSQL")||!store.SecurityGroups.Any(x=>x.Id==securityGroupId&&x.VpcId==sub.VpcId))return BadRequest("Choose a valid identifier, engine and same-VPC network resources.");if(db.Set<ManagedDatabase>().Any(d=>d.Name==name))return Conflict("Identifier in use.");var d=new ManagedDatabase(Guid.NewGuid().ToString("N"),name,engine,sub.VpcId,subnetId,securityGroupId,name+".rds.local",engine=="MySQL"?3306:5432);db.Add(d);store.Log(HttpContext.Session.GetString("user")!,d.Id,"Create database");return RedirectToAction(nameof(Index));}
    [HttpPost] public IActionResult State(string id,string state){var d=db.Find<ManagedDatabase>(id);if(d==null)return NotFound();if(state is not ("Running" or "Stopped"))return BadRequest();d.State=state;store.Log(HttpContext.Session.GetString("user")!,id,state);return RedirectToAction(nameof(Index));}
}
