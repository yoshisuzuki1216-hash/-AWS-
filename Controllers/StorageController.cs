using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// バケットの所有者のみ変更を許可し、読み取りは公開設定または指定読取者にも許可する。
public record StoragePage(string User,List<LabBucket> Buckets,List<LabObject> Objects);
public class StorageController(LabDbContext db,CloudStore store):Controller
{
    string Actor=>HttpContext.Session.GetString("user")!;
    IActionResult Done(string id,string action){store.Log(Actor,id,action);return RedirectToAction(nameof(Index));}
    [HttpGet] public IActionResult Index(){var buckets=db.Set<LabBucket>().AsNoTracking().ToList().Where(b=>ObjectStorage.CanRead(b,Actor)).ToList();var names=buckets.Select(b=>b.Name).ToArray();return View(new StoragePage(Actor,buckets,db.Set<LabObject>().AsNoTracking().Where(o=>names.Contains(o.Bucket)).ToList()));}
    [HttpPost] public IActionResult Create(string name){if(!ObjectStorage.ValidName(name))return BadRequest("Use 3–63 lowercase letters, digits or hyphens.");if(db.Find<LabBucket>(name)!=null)return Conflict("Bucket name already in use.");db.Add(new LabBucket(name,Actor));return Done(name,"Create bucket");}
    [HttpPost] public IActionResult Policy(string bucket,bool publicRead,string? reader){var b=db.Find<LabBucket>(bucket);if(b==null)return NotFound();if(b.Owner!=Actor)return StatusCode(403);b.PublicRead=publicRead;b.Reader=reader?.Trim();return Done(bucket,"Update bucket policy");}
    [HttpPost] public IActionResult DeleteBucket(string bucket){var b=db.Find<LabBucket>(bucket);if(b==null)return NotFound();if(b.Owner!=Actor)return StatusCode(403);if(db.Set<LabObject>().Any(o=>o.Bucket==bucket))return Conflict("Empty bucket first.");db.Remove(b);return Done(bucket,"Delete bucket");}
    [HttpPost,RequestSizeLimit(17*1024*1024)] public async Task<IActionResult> Upload(string bucket,string key,IFormFile? file,CancellationToken cancel){var b=db.Find<LabBucket>(bucket);if(b==null)return NotFound();if(b.Owner!=Actor)return StatusCode(403);if(file==null||file.Length>ObjectStorage.MaxBytes||!ObjectStorage.ValidKey(key))return BadRequest("Invalid key or file (limit 16 MiB).");if(db.Set<LabObject>().Any(o=>o.Bucket==bucket&&o.Key==key))return Conflict("Key already exists.");using var input=file.OpenReadStream();var item=await new ObjectStorage(db).Put(bucket,key,input,file.ContentType,cancel);return Done(item.Id,"Upload object");}
    [HttpGet] public IActionResult Download(string id){var o=db.Find<LabObject>(id);if(o==null)return NotFound();if(!ObjectStorage.CanRead(db.Find<LabBucket>(o.Bucket)!,Actor))return StatusCode(403);return File(new ObjectStorage(db).Open(o),"application/octet-stream",o.Key.Split('/')[^1]);}
    [HttpPost] public IActionResult DeleteObject(string id){var o=db.Find<LabObject>(id);if(o==null)return NotFound();if(db.Find<LabBucket>(o.Bucket)!.Owner!=Actor)return StatusCode(403);new ObjectStorage(db).Delete(o);return Done(id,"Delete object");}
}
