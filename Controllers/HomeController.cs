// リソースの集計元をダッシュボードへ渡す。
using Microsoft.AspNetCore.Mvc; public class HomeController(CloudStore store):Controller {public IActionResult Index()=>View(store);}
