using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Daylist {
 public class Item {
  public string id {get;set;} = "";
  public string title {get;set;} = "";
  public string category {get;set;} = "Personal";
  public string project {get;set;} = "";
  public string mode {get;set;} = "scheduled";
  public string date {get;set;} = "";
  public bool done {get;set;}
  public string doneDate {get;set;} = "";
 }
 public class Project { public string id {get;set;} = ""; public string title {get;set;} = ""; public string category {get;set;} = "Personal"; }
 public class Record { public string stamp {get;set;} = ""; public bool deleted {get;set;} public object value {get;set;} }
 public class Wire { public int version {get;set;} = 1; public Dictionary<string,Record> records {get;set;} = new Dictionary<string,Record>(); }
 public class State { public List<Item> tasks {get;set;} = new List<Item>(); public List<Project> projects {get;set;} = new List<Project>(); public long revision {get;set;} public Dictionary<string,Record> records {get;set;} }
 public class Store {
  public static readonly string[] Categories = {"Personal","KidZone","Tech","Production","Other"};
  public static string Today => DateTime.Today.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
  public const string PhoneUrl = "https://frederriceh.github.io/Daylist-App/";
  readonly string path, tokenPath;
  readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 2*1024*1024 };
  readonly HttpClient http = new HttpClient(new HttpClientHandler {AllowAutoRedirect=false}) {Timeout=TimeSpan.FromSeconds(12)};
  readonly SemaphoreSlim syncing = new SemaphoreSlim(1);
  string token = "";
  int generation;
  public State Data {get; private set;}
  public string Status {get; private set;} = "Not connected";
  public bool Connected => token.Length != 0;
  public Store(string dir = null) {
   dir = dir ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Daylist", "Data");
   Directory.CreateDirectory(dir); path = Path.Combine(dir,"tasks.json"); tokenPath = Path.Combine(dir,"github-key.dat");
   Data = File.Exists(path) ? json.Deserialize<State>(File.ReadAllText(path)) : new State();
   if(Data == null || Data.tasks == null || Data.projects == null) throw new InvalidDataException("Daylist data could not be read. The existing file has not been changed.");
   if(Data.records == null) {
    Data.records = new Dictionary<string,Record>();
    foreach(var t in Data.tasks) Write(Data.records,"t:"+t.id,t);
    foreach(var p in Data.projects) Write(Data.records,"p:"+p.id,p);
    Save(Data.records);
   } else Data=Materialize(Data.records);
   if(File.Exists(tokenPath)) { try { token = Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(tokenPath),null,DataProtectionScope.CurrentUser)); Status = "Waiting to sync"; } catch(CryptographicException) { Status="Saved token could not be read; reconnect GitHub."; } }
  }
  static string ID() => Guid.NewGuid().ToString("N");
  static bool ValidDate(string x) => DateTime.TryParseExact(x,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out _);
  static void Validate(Item t) {
   if(t==null || String.IsNullOrWhiteSpace(t.title) || t.title.Length>300 || !Categories.Contains(t.category) || !(t.mode=="draft" || t.mode=="backlog" || t.mode=="scheduled" && ValidDate(t.date))) throw new InvalidDataException("Invalid task.");
  }
  static void Validate(Project p) {
   if(p==null || String.IsNullOrWhiteSpace(p.title) || p.title.Length>100 || !Categories.Contains(p.category)) throw new InvalidDataException("Invalid project.");
  }
  static string Stamp(Dictionary<string,Record> records) {
   long n=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
   foreach(var r in records.Values) { if(r.stamp!=null && Int64.TryParse(r.stamp.Split('-')[0],out long v) && v>=n) n=checked(v+1); }
   return n.ToString("D13",CultureInfo.InvariantCulture)+"-"+ID().Substring(0,16);
  }
  void Write(Dictionary<string,Record> records,string k,object value) { records[k]=new Record {stamp=Stamp(records),deleted=value==null,value=value}; }
  static Dictionary<string,Record> Copy(Dictionary<string,Record> r) => new Dictionary<string,Record>(r);
  State Materialize(Dictionary<string,Record> records) {
   var s=new State{revision=Data.revision,records=records};
   foreach(var kv in records.OrderBy(x=>x.Key,StringComparer.Ordinal)) {
    if(kv.Value==null || String.IsNullOrWhiteSpace(kv.Value.stamp)) throw new InvalidDataException("Invalid sync record.");
    if(kv.Value.deleted) continue;
    if(kv.Key.StartsWith("t:",StringComparison.Ordinal)) { var t=(kv.Value.value as Item ?? json.ConvertToType<Item>(kv.Value.value)); Validate(t); if(kv.Key!="t:"+t.id) throw new InvalidDataException("Invalid task ID."); s.tasks.Add(t); }
    else if(kv.Key.StartsWith("p:",StringComparison.Ordinal)) { var p=(kv.Value.value as Project ?? json.ConvertToType<Project>(kv.Value.value)); Validate(p); if(kv.Key!="p:"+p.id) throw new InvalidDataException("Invalid project ID."); s.projects.Add(p); }
    else throw new InvalidDataException("Unrecognised record.");
   }
   return s;
  }
  static void Atomic(string p,byte[] data) {
   string tmp=p+"."+Guid.NewGuid().ToString("N")+".tmp";
   try { using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {f.Write(data,0,data.Length); f.Flush(true);} if(File.Exists(p)) File.Replace(tmp,p,null); else File.Move(tmp,p); } finally { if(File.Exists(tmp)) File.Delete(tmp); }
  }
  void Save(Dictionary<string,Record> records) { State s=Materialize(records); s.revision=Data.revision+1; Atomic(path,Encoding.UTF8.GetBytes(json.Serialize(s))); Data=s; }
  public void Put(Item t) {
   t.title=(t.title??"").Trim(); if(t.id=="") t.id=ID();
   if(t.project!="" && !Data.projects.Any(p=>p.id==t.project)) throw new InvalidDataException("Project no longer exists.");
   if(t.mode=="backlog" && t.project=="") throw new InvalidDataException("Choose a project.");
   if(t.mode!="scheduled") t.date="";
   Validate(t); var r=Copy(Data.records); Write(r,"t:"+t.id,t); Save(r);
  }
  public Item Clone(Item t) => json.Deserialize<Item>(json.Serialize(t));
  public void Put(Project p) { p.title=(p.title??"").Trim(); if(p.id=="")p.id=ID(); Validate(p); var r=Copy(Data.records); Write(r,"p:"+p.id,p); Save(r); }
  public void Delete(Item t) { var r=Copy(Data.records); Write(r,"t:"+t.id,null); Save(r); }
  public void Configure(string value) {
   value=value.Trim(); if(value!=""&&!value.StartsWith("github_pat_",StringComparison.Ordinal)) throw new InvalidDataException("Use a fine-grained GitHub token.");
   if(value=="") { if(File.Exists(tokenPath))File.Delete(tokenPath); } else Atomic(tokenPath,ProtectedData.Protect(Encoding.UTF8.GetBytes(value),null,DataProtectionScope.CurrentUser));
   token=value; generation++; Status=Connected?"Waiting to sync":"Not connected";
  }
  async Task<Dictionary<string,object>> Request(string key,HttpMethod method,string suffix,object payload=null) {
   using(var req=new HttpRequestMessage(method,"https://api.github.com/repos/FrederriceH/Daylist-Sync"+suffix)) {
    req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",key); req.Headers.UserAgent.ParseAdd("Daylist/2.1");
    req.Headers.Accept.ParseAdd("application/vnd.github+json"); req.Headers.Add("X-GitHub-Api-Version","2022-11-28");
    if(payload!=null) req.Content=new StringContent(json.Serialize(payload),Encoding.UTF8,"application/json");
    using(var res=await http.SendAsync(req,HttpCompletionOption.ResponseHeadersRead)) {
     if(!res.IsSuccessStatusCode) throw new InvalidOperationException("GitHub HTTP "+(int)res.StatusCode);
     using(var stream=await res.Content.ReadAsStreamAsync()) using(var ms=new MemoryStream()) {
      byte[] buf=new byte[8192]; int n;
      while((n=await stream.ReadAsync(buf,0,buf.Length))>0){ if(ms.Length+n>2*1024*1024)throw new InvalidDataException("Sync response too large."); ms.Write(buf,0,n); }
      return json.Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(ms.ToArray()));
     }
    }
   }
  }
  static bool Same(Dictionary<string,Record> a,Dictionary<string,Record> b) => a.Count==b.Count && a.All(x=>b.TryGetValue(x.Key,out var r)&&r.stamp==x.Value.stamp);
  public async Task Sync() {
   if(!Connected || !await syncing.WaitAsync(0)) return;
   string key=token; int gen=generation;
   try {
    var meta=await Request(key,HttpMethod.Get,"");
    if(gen!=generation)return;
    if(!(meta["private"] is bool priv && priv)) throw new InvalidDataException("Data repository must be private.");
    var file=await Request(key,HttpMethod.Get,"/contents/daylist.json");
    if(gen!=generation)return;
    var remote=json.Deserialize<Wire>(Encoding.UTF8.GetString(Convert.FromBase64String((string)file["content"])));
    if(remote==null||remote.version!=1||remote.records==null)throw new InvalidDataException("Unsupported sync data.");
    Materialize(remote.records);
    var merged=Copy(Data.records);
    foreach(var x in remote.records) if(!merged.TryGetValue(x.Key,out var old)||StringComparer.Ordinal.Compare(x.Value.stamp,old.stamp)>0) merged[x.Key]=x.Value;
    if(!Same(merged,Data.records)) Save(merged);
    if(!Same(merged,remote.records)) {
     byte[] bytes=Encoding.UTF8.GetBytes(json.Serialize(new Wire{records=merged})); if(bytes.Length>750000) throw new InvalidDataException("Sync data exceeds size limit.");
     await Request(key,HttpMethod.Put,"/contents/daylist.json",new {message="Daylist sync",content=Convert.ToBase64String(bytes),sha=(string)file["sha"]});
    }
    if(gen==generation)Status="Synced · "+DateTime.Now.ToString("HH:mm");
   } catch(Exception ex) { if(gen==generation)Status=ex.Message+" — retrying"; } finally { syncing.Release(); }
  }
  public static void SelfTest() {
   var dir=Path.Combine(Path.GetTempPath(),"Daylist-test-"+Guid.NewGuid().ToString("N"));
   try {
    Directory.CreateDirectory(dir);
    File.WriteAllText(Path.Combine(dir,"tasks.json"),"{\"tasks\":[{\"id\":\"legacy\",\"title\":\"Legacy draft\",\"category\":\"Personal\",\"mode\":\"draft\"}],\"projects\":[],\"revision\":5}");
    var s=new Store(dir); if(s.Data.tasks.Count!=1||!s.Data.records.ContainsKey("t:legacy"))throw new Exception("migration"); s.Delete(s.Data.tasks[0]); var p=new Project{title="Project",category="Tech"}; s.Put(p);
    var t=new Item{title="Yesterday",category="Tech",date=DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd"),project=p.id}; s.Put(t);
    var reopened=new Store(dir); if(reopened.Data.tasks.Count!=1||reopened.Data.projects.Count!=1)throw new Exception("reopen");
    t=reopened.Clone(reopened.Data.tasks[0]); t.done=true;t.doneDate=Today;reopened.Put(t); if(!reopened.Data.tasks[0].done)throw new Exception("completion");
    reopened.Delete(t); var end=new Store(dir); if(end.Data.tasks.Count!=0||!end.Data.records["t:"+t.id].deleted)throw new Exception("deletion");
   } finally { Directory.Delete(dir,true); }
  }
 }
}
