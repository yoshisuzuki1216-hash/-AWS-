// CloudStore の操作履歴を表示する。
using Microsoft.AspNetCore.Mvc; public class ActivityController(CloudStore s):Controller {public IActionResult Index()=>View(s);}
