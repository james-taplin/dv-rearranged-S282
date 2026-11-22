param(
 [string]$OutputDirectory=(Join-Path $PSScriptRoot 'build\quartering-hotfix\express'),
 [string]$SourcePath=(Join-Path $PSScriptRoot 'RearrangedS282/WheelRearranger.cs')
)
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$OutputDirectory=(Resolve-Path -LiteralPath $OutputDirectory).Path
function Extract([string]$text,[string]$marker){
 $a=$text.IndexOf($marker);if($a -lt 0){throw $marker};$b=$text.IndexOf('{',$a);$depth=0
 for($i=$b;$i -lt $text.Length;$i++){if($text[$i] -eq '{'){$depth++};if($text[$i] -eq '}'){$depth--;if($depth -eq 0){return $text.Substring($a,$i-$a+1)}}};throw $marker
}
function Expression([string]$file,[string]$marker){$s=Get-Content -LiteralPath (Join-Path $PSScriptRoot $file) -Raw;$a=$s.IndexOf($marker);if($a -lt 0){throw $marker};$s.Substring($a,$s.IndexOf(';',$a)-$a+1)}
$source=Get-Content -LiteralPath $SourcePath -Raw
$dispatch=Extract $source 'private void ApplyLegacyGeometry('
$actualMethods=@('ShowFourLeadingWheels','ShowTwoLeadingWheels','ShowProper4LeadingWheels','ShowTwoTrailingWheelsFor482','ShowTwoTrailingWheelsFor10CoupledVanilla')
$leading=($actualMethods|ForEach-Object {Extract $source "private void $_()"}) -join "`n"
$additional=Extract (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'RearrangedS282/WheelRearranger.Additional.cs') -Raw) 'private void AlignAdditionalPoweredAxles('
$clear=Expression 'RearrangedS282/WheelRearranger.LargeDriverClearance.cs' 'internal static bool UsesReservoirClearance('
$casings=Expression 'RearrangedS282/WheelRearranger.CylinderCasings.cs' 'private static bool UsesFullCylinderCasings('
$methods=@([regex]::Matches($dispatch,'\b(Show\w+|Hide\w+|ResetBody|ResetToFourCoupled|ApplyGiantSingleDriverPrototype)\(')|ForEach-Object{$_.Groups[1].Value}|Sort-Object -Unique)
$leaf=foreach($name in $methods){if($name -notin $actualMethods){
 $extra=if($name -eq 'HideLeadingWheels'){'firstFrontAxle.gameObject.SetActive(false);secondFrontAxle.gameObject.SetActive(false);'}elseif($name -eq 'HideTrailingWheels'){'firstRearAxle.gameObject.SetActive(false);secondRearAxle.gameObject.SetActive(false);thirdRearAxle.gameObject.SetActive(false);secondRearAxleSupport.gameObject.SetActive(false);'}else{''}
 "private void $name(){Calls.Add(`"$name`");$extra}"
}}
$actual=@"
using System;using System.Collections.Generic;using System.Linq;using UnityEngine;
namespace UnityEngine {
 public struct Vector2 { public Vector2(float x,float y){} }
 public struct Vector3 { public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;} }
 public class GameObject { public bool activeSelf;public void SetActive(bool value)=>activeSelf=value; }
 public class Transform { public Transform transform=>this;public Vector3 localPosition,localScale;public GameObject gameObject=new();public Transform Find(string path)=>this;public T[] GetComponents<T>()=>Array.Empty<T>(); }
 public class WheelRotationViaCode { public float wheelRadius; }
}
namespace RearrangedS282 {
 internal sealed class Settings {internal enum X82Options{vanilla,small_wheels,small_wheels_alternate}internal enum X102Options{vanilla,small_wheels}internal X82Options x42Options,x82Options;internal X102Options x62Options,x102Options;internal bool show8CoupledValveGear=true;}
 internal static class Main {internal static Settings settings=new();internal static Logger Logger=new();}
 internal sealed class Logger{internal void Log(string text){}}
 internal sealed class Split{internal void MovePilot(Vector2 position){}}
 internal sealed class WheelRearranger {
 private sealed class Car { internal Transform transform=new(); } private Car loco=new();
 private Settings ArrangementSettings=>Main.settings;
 private void MoveArrangementPilot(Vector2 position)=>splitS282A.MovePilot(position); // Body-positioning boundary; trailing-wheel geometry executes below.
 private WheelArrangementType currentWA=WheelArrangementType.s282;private float derailModifier;private Split splitS282A=new();private Transform frontHandrail=new();
 internal List<string> Calls=new();internal List<(Transform,Transform)> Alignments=new();
 internal Transform firstFrontAxle=new(),secondFrontAxle=new();
 internal Transform firstRearAxle=new(),secondRearAxle=new(),thirdRearAxle=new(),secondRearAxleSupport=new();
 private Transform firstFrontAxleSupport=new(),firstFrontAxleSupportLOD=new(),secondFrontAxleSupport=new(),secondFrontAxleSupportLOD=new();
 private Transform driveAxle1=new(),driveAxle2=new(),driveAxle3=new(),driveAxle4=new();
 private Transform firstRightDriveWheel=new(),secondRightDriveWheel=new(),thirdRightDriveWheel=new(),fourthRightDriveWheel=new();private Transform[] giantSingleWheels={new(),new()};
 private Transform ResolvePresentedWheel(Transform t)=>t;
 private void AlignAdditionalAxle(Transform a,Transform b)=>Alignments.Add((a,b));
 $dispatch
 $leading
 $additional
 $clear
 $casings
 $($leaf -join "`n")
 internal void Apply(int id){Calls.Clear();Alignments.Clear();ApplyLegacyGeometry(id);AlignAdditionalPoweredAxles(id);}
 internal bool CorrectFourAxles=>Alignments.SequenceEqual(new[]{(driveAxle1,firstRightDriveWheel),(driveAxle2,secondRightDriveWheel),(driveAxle3,thirdRightDriveWheel),(driveAxle4,fourthRightDriveWheel)});
 internal static bool FullCasings(int id)=>UsesFullCylinderCasings(id);
 }
 internal static class Program {
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static void Main(string[] args){
  Check((int)WheelArrangementType.s482Big==48 && WheelArrangement.SupportedCount>48 && WheelArrangement.WheelArrangementNames[48]=="4-8-2 Express","Retained Express identity at ID48 as the catalogue grows");
  Check(WheelArrangement.WheelArrangementNames[16]=="4-8-2 Mountain" && WheelArrangement.WheelArrangementNames[48]=="4-8-2 Express","Retained Mountain and distinct Express");
  Check(string.Join("-",WheelArrangement.LocomotiveWheels(48))=="4-8-2" && WheelArrangement.NumOfNondrivenWheels[48]==6,"Four drivers and three carrying axles");
  Check(PoweredTenderPolicy.Supports(48),"Powered tender is available");
  foreach(Settings.X82Options style in Enum.GetValues(typeof(Settings.X82Options))){
   RearrangedS282.Main.settings.x82Options=style;var r=new WheelRearranger();r.Apply(48);
   Check(r.Calls.Contains("Show8BigDrivers")&&!r.Calls.Contains("Show8RearDrivers"),"Reuses express drivetrain, not small Mountain drivers");
   Check(r.firstFrontAxle.gameObject.activeSelf&&r.secondFrontAxle.gameObject.activeSelf,"Both leading axles present");
   Check(r.firstFrontAxle.localPosition.z==2.75f&&r.secondFrontAxle.localPosition.z==1.45f,"Forward truck position leaves room for large drivers");
   Check(r.Calls.Contains(style==Settings.X82Options.vanilla?"ShowTwoTrailingWheelsVanilla":"ShowTwoTrailingWheels"),"Express trailing truck matches large-driver Mikado policy");
   Check(r.CorrectFourAxles,"All four physical driver anchors follow displayed wheels");
   Check(WheelRearranger.UsesReservoirClearance(48)&&WheelRearranger.FullCasings(48),"Reservoir clearance and normalized cylinder casings included");
   r.Apply(16);Check(r.Calls.Contains("Show8RearDrivers")&&r.firstFrontAxle.gameObject.activeSelf&&r.secondFrontAxle.gameObject.activeSelf,"Existing Mountain drivers and both leading axles retained");
   int trailers=new[]{r.firstRearAxle,r.secondRearAxle,r.thirdRearAxle}.Count(t=>t.gameObject.activeSelf);
   Check(trailers==1,"Mountain retains exactly one trailing axle for "+style);
   var trailer=style==Settings.X82Options.vanilla?r.firstRearAxle:r.secondRearAxle;
   // Fleet rule (18 Nov 2026): the large vanilla wheel sits 0.1 m further back.
   Check(trailer.gameObject.activeSelf&&trailer.localPosition.z==(style==Settings.X82Options.vanilla?-3.2f:-3.1f),"Mountain uses its authored trailing axle position for "+style);
   Check(r.secondRearAxleSupport.gameObject.activeSelf,"Mountain trailing support is active for "+style);
   Check(2+4+trailers==WheelArrangement.LocomotiveWheels(16).Sum()/2,"Mountain has seven physical axle selections for "+style);
   r.Apply(13);Check(r.Calls.Contains("Show8BigDrivers")&&!r.secondFrontAxle.gameObject.activeSelf,"Existing express Mikado route retained");
  }
  var result=new{passed=true,checks,scope="Actual production arrangement dispatcher, Mountain/Express leading helpers, Mountain trailing helpers, axle-alignment dispatch and appearance predicates. Transform/reset/driver leaves are managed stand-ins; full native bogie registration, clearance and motion remain game checks."};
  System.IO.File.WriteAllText(args[0],System.Text.Json.JsonSerializer.Serialize(result));Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(result));
 }
}
}
"@
Set-Content -LiteralPath (Join-Path $OutputDirectory 'ActualExpress.cs') -Value $actual -Encoding utf8
$project=@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><DefineConstants>B99_ALL_STANDARD</DefineConstants><EnableDefaultCompileItems>false</EnableDefaultCompileItems><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources><NoWarn>CS0649</NoWarn></PropertyGroup><ItemGroup><Compile Include="$OutputDirectory/ActualExpress.cs"/><Compile Include="$PSScriptRoot/RearrangedS282/WheelArrangement.cs"/><Compile Include="$PSScriptRoot/RearrangedS282/PoweredTenderPolicy.cs"/></ItemGroup></Project>
"@
$path=Join-Path $OutputDirectory 'Express.csproj';Set-Content -LiteralPath $path -Value $project -Encoding utf8
& 'C:\Program Files\dotnet\dotnet.exe' run --project $path -c Release -- (Join-Path $OutputDirectory 'validation.json')
if($LASTEXITCODE -ne 0){throw 'Express arrangement integration validation failed'}
