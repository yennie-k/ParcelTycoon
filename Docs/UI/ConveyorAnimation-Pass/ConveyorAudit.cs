using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class ConveyorAudit {
 const string W="C:/Unity/Projects/my/ParcelTycoon-UI/Docs/UI/ConveyorAnimation-Pass/";
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static SortingStation s;static Camera cam;static int frame=-1;static IEnumerator test;static double deadline;
 static object Get(string f)=>typeof(SortingStation).GetField(f,F).GetValue(s);
 static void Call(string m)=>typeof(SortingStation).GetMethod(m,F).Invoke(s,null);
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 public static void Run(){EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainScene.unity");SessionState.SetBool("ConveyorAudit",true);EditorApplication.isPlaying=true;}
 [InitializeOnLoadMethod]static void Init(){EditorApplication.update+=Tick;}
 static void Tick(){if(!SessionState.GetBool("ConveyorAudit",false)||!EditorApplication.isPlaying||SaveManager.Instance==null||!SaveManager.Instance.IsReady)return;try{if(test==null){deadline=EditorApplication.timeSinceStartup+100;test=Exercise();}Check(EditorApplication.timeSinceStartup<deadline,"test timeout");if(frame==Time.frameCount)return;frame=Time.frameCount;if(test.MoveNext())return;Debug.Log("CONVEYOR_PLAY_PASS: all levels, timing, upgrade snapshot, pause, reactivation, queues/full, destruction and capture");SessionState.SetBool("ConveyorAudit",false);EditorApplication.Exit(0);}catch(Exception e){Debug.LogException(e);SessionState.SetBool("ConveyorAudit",false);EditorApplication.Exit(1);}}
 static ParcelBox Box()=>UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/ParcelBox.prefab")).GetComponent<ParcelBox>();
 static void Clear(){foreach(string f in new[]{"inputBoxes","outputBoxes"}){var list=(List<ParcelBox>)Get(f);foreach(var b in list)if(b!=null)UnityEngine.Object.DestroyImmediate(b.gameObject);list.Clear();}}
 static ParcelBox Start(){var b=Box();Check(s.TryAddInputBox(b),"accept");Call("StartNextSorting");Check(b.CurrentState==ParcelBox.BoxState.Sorting&&!b.IsAvailable&&!b.GetComponent<Collider>().enabled,"sorting ownership/collider");Check(b.transform.parent==(Transform)Get("sortingPoint"),"parent retained");Check(Vector3.Distance(b.transform.position,new Vector3(-.55f,2.7f,5))<.001f,"start position");return b;}
 static IEnumerator Exercise(){s=UnityEngine.Object.FindFirstObjectByType<SortingStation>();s.enabled=false;cam=Camera.main;
 foreach(var a in UnityEngine.Object.FindObjectsByType<InputWorkerAI>(FindObjectsInactive.Include,FindObjectsSortMode.None))a.enabled=false;foreach(var a in UnityEngine.Object.FindObjectsByType<WorkerAI>(FindObjectsInactive.Include,FindObjectsSortMode.None))a.enabled=false;foreach(var a in UnityEngine.Object.FindObjectsByType<BoxSpawner>(FindObjectsSortMode.None))a.enabled=false;
 foreach(var a in UnityEngine.Object.FindObjectsByType<ParcelBox>(FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(a.gameObject);
 yield return null;yield return null;
 for(int level=1;level<=4;level++){Clear();s.RestoreSortingLevel(level);float duration=s.SortingTime;var b=Start();float start=Time.time,lastX=b.transform.position.x;bool mid=false,right=false;int movie=0;
 if(level==1){Capture("left");Movie(movie++);}
 while(b.CurrentState==ParcelBox.BoxState.Sorting){float progress=(b.transform.position.x+.55f)/1.1f;Check(b.transform.position.x>=lastX-.0001f&&progress>=-.001f&&progress<=1.001f,"monotonic travel");lastX=b.transform.position.x;Check(Mathf.Abs(b.transform.position.y-2.7f)<.001f&&Mathf.Abs(b.transform.position.z-5)<.001f,"height/center");var bb=b.GetComponent<Renderer>().bounds;Check(bb.min.x>=-1.15f&&bb.max.x<=1.15f,"belt footprint");Check(Mathf.Abs(bb.min.y-2.2f)<.001f,"floor");
 foreach(var r in s.transform.Find("SortingVisualRoot").GetComponentsInChildren<Renderer>())Check(!bb.Intersects(r.bounds),"frame/roller intersection "+r.name);
 if(level==1&&progress>=.45f&&!mid){Capture("center");mid=true;}if(level==1&&progress>=.92f&&!right){Capture("right");right=true;}
 if(level==1&&progress>=movie/10f&&movie<10)Movie(movie++);
 yield return null;}
 float elapsed=Time.time-start;Check(Mathf.Abs(elapsed-duration)<Mathf.Max(.15f,Time.deltaTime*2),"duration "+level+" "+elapsed);Check(s.InputCount==0&&s.OutputCount==1&&b.CurrentState==ParcelBox.BoxState.Sorted&&b.IsAvailable&&b.GetComponent<Collider>().enabled,"output transition");Check(Vector3.Distance(b.transform.position,new Vector3(3.5f,.75f,4))<.001f,"output coordinate");Debug.Log($"CONVEYOR_LEVEL_PASS: level={level}; configured={duration:F4}; actual={elapsed:F4}; distance=1.1; material={b.GetComponent<Renderer>().sharedMaterial.name}");if(level==1){Capture("sorted-output");Movie(10);}}
 Clear();s.RestoreSortingLevel(1);var box=Start();float t=Time.time;while(Time.time-t<.3f)yield return null;s.UpgradeSortingSpeed();while(box.CurrentState==ParcelBox.BoxState.Sorting)yield return null;Check(Mathf.Abs(Time.time-t-2)<.15f,"inflight upgrade duration");Check(Mathf.Abs(s.SortingTime-1.6f)<.001f,"next upgrade time");Debug.Log("CONVEYOR_UPGRADE_PASS: in-flight 2.0; next 1.6");
 Clear();box=Start();yield return null;yield return null;Vector3 paused=box.transform.position;Time.timeScale=0;double until=EditorApplication.timeSinceStartup+.4;while(EditorApplication.timeSinceStartup<until){Check(box.transform.position==paused&&box.CurrentState==ParcelBox.BoxState.Sorting,"pause freeze");yield return null;}Time.timeScale=1;while(box.CurrentState==ParcelBox.BoxState.Sorting)yield return null;Debug.Log("CONVEYOR_PAUSE_PASS");
 Clear();box=Start();yield return null;yield return null;paused=box.transform.position;s.enabled=true;s.gameObject.SetActive(false);until=EditorApplication.timeSinceStartup+.3;while(EditorApplication.timeSinceStartup<until)yield return null;s.gameObject.SetActive(true);Check(Vector3.Distance(paused,box.transform.position)<.001f,"reactivation preserves progress");while(box.CurrentState==ParcelBox.BoxState.Sorting)yield return null;s.enabled=false;Debug.Log("CONVEYOR_REACTIVATE_PASS");
 Clear();box=Start();yield return null;box.gameObject.SetActive(false);paused=box.transform.position;until=EditorApplication.timeSinceStartup+.2;while(EditorApplication.timeSinceStartup<until)yield return null;Check(box.transform.position==paused&&s.OutputCount==0,"inactive cargo retained");box.gameObject.SetActive(true);while(box.CurrentState==ParcelBox.BoxState.Sorting)yield return null;Debug.Log("CONVEYOR_CARGO_INACTIVE_PASS");
 Clear();box=Start();UnityEngine.Object.Destroy(box.gameObject);yield return null;yield return null;yield return null;Check(!s.IsBusy&&s.OutputCount==0,"destroyed current cleanup");
 s.SetStorageCapacity(5,5);s.RestoreSortingLevel(4);for(int i=0;i<5;i++)Check(s.TryAddInputBox(Box()),"queue fill");s.enabled=true;while(s.OutputCount<5||s.IsBusy)yield return null;Check(s.InputCount==0,"five continuous");Check(s.TryAddInputBox(Box()),"queue while full");for(int i=0;i<5;i++)yield return null;Check(!s.IsBusy&&s.InputCount==1,"full blocks start");var first=((List<ParcelBox>)Get("outputBoxes"))[0];var holder=new GameObject("TestHolder").transform;first.PickUp(holder,Vector3.zero);while(s.InputCount>0||s.IsBusy)yield return null;Check(s.OutputCount==5,"resume after full");Debug.Log("CONVEYOR_QUEUE_FULL_PASS: five continuous; sixth waits; pickup resumes; no duplicate/missing");
 Clear();s.enabled=false;box=Start();s.TryAddInputBox(Box());s.TryAddInputBox(Box());UnityEngine.Object.Destroy(box.gameObject);s.enabled=true;float raceStart=Time.time;while(s.InputCount>0||s.IsBusy)yield return null;Check(s.OutputCount==2&&Time.time-raceStart>=1.5f,"destroy/next coroutine ownership");Debug.Log("CONVEYOR_DESTROY_NEXT_PASS: destroyed parcel cannot complete newer parcel");
 Clear();s.SetStorageCapacity(10,10);for(int i=0;i<7;i++)s.TryAddInputBox(Box());
 foreach(string f in new[]{"inputWorker","deliveryWorker"})((PurchaseZone)typeof(SaveManager).GetField(f,F).GetValue(SaveManager.Instance)).RestoreState(new PurchaseSaveData{purchased=true});
 var iw=UnityEngine.Object.FindObjectsByType<InputWorkerAI>(FindObjectsInactive.Include,FindObjectsSortMode.None).First();iw.gameObject.SetActive(true);iw.SetMaxCarryCount(3);iw.enabled=true;
 var ow=UnityEngine.Object.FindObjectsByType<WorkerAI>(FindObjectsInactive.Include,FindObjectsSortMode.None).First();ow.gameObject.SetActive(true);ow.enabled=true;
 foreach(var sp in UnityEngine.Object.FindObjectsByType<BoxSpawner>(FindObjectsSortMode.None))sp.enabled=true;
 var player=UnityEngine.Object.FindFirstObjectByType<PlayerMovement>();player.enabled=false;var carry=player.GetComponent<PlayerCarry>();typeof(PlayerCarry).GetMethod("PickUpBox",F).Invoke(carry,new object[]{Box()});player.transform.position=new Vector3(-3,1,1.7f);Physics.SyncTransforms();
 Vector3 iwStart=iw.transform.position,owStart=ow.transform.position;float liveStart=Time.time;bool moving=false;while(Time.time-liveStart<3.5f){if(s.IsBusy)moving=true;yield return null;}Check(moving&&carry.CarryCount==0,"concurrent sorting and player transfer");Check(Vector3.Distance(iwStart,iw.transform.position)>.1f&&Vector3.Distance(owStart,ow.transform.position)>.1f,"both workers working");Capture("live-workers-player");Debug.Log("CONVEYOR_CONCURRENT_PASS: actual animated sorting, player trigger delivery, both workers moving; input worker capacity 3");

 }
 static void Capture(string n){foreach(int w in new[]{1920,960})Render(n,w);}
 static void Movie(int n)=>Render("frame-"+n.ToString("D2"),960);
 static void Render(string n,int w){s.GetComponent<SortingStatusUI>().Refresh();cam.aspect=16f/9;foreach(var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))if(c.isRootCanvas){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=cam;c.planeDistance=1;}Canvas.ForceUpdateCanvases();foreach(var t in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))t.ForceMeshUpdate();var rt=new RenderTexture(w,w*9/16,24);cam.targetTexture=rt;cam.Render();cam.Render();RenderTexture.active=rt;var tex=new Texture2D(w,w*9/16,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,w*9/16),0,0);tex.Apply();File.WriteAllBytes(W+n+"-"+w+".png",tex.EncodeToPNG());cam.targetTexture=null;RenderTexture.active=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}
}
