// Offline loudness of stock and compound chuffs: the production CompoundSteamCycle through the game's own chuff curves and the
// installed RealisticChuffs.Core synthesiser. Console project: this file, RearrangedS282/CompoundSteamCycle.cs (B99_ALL_STANDARD), that DLL.
using System;using System.Linq;using System.Threading.Tasks;using RearrangedS282;using RealisticChuffs.Core;
class P{
 static double B(double p)=>Math.Max(1,p)*(1+1.4*Math.Max(0,Math.Min(1,(p-1)*4)));
 const double S=.711,BoilerC=300;
 static double Db(double x)=>x<=0?-99:20*Math.Log10(x);
 static double Pc(double p)=>p<=1?0:p<2?(p-1)*.6987*(1.5-.5*(p-1))+0:Math.Min(1,.6987+.3013*Math.Min(1,(p-2)/9)); // close to the stock Hermite curve
 // stock recorded chuffs: single beats to 2 Hz, loops above
 static double Native(double p,double f){double one=f<1?1:f<2?2-f:0,loop=f<1?0:f<2?f-1:1;return one*Pc(p)+loop*Math.Clamp((p-1)/6,0,1);}
 static double Synth(double chest,double cut,double turns){ if(turns==0)return 0;
  var e=new ChuffEngine{PrototypeBore=.66f,PrototypeStroke=.762f,FullSuperheat=136,WorkingPressure=15};
  var v=new ExhaustVoice(ExhaustSpecs.For(e.Figures(2,.61f,.711f,1)),new ExhaustTuning(),24000,7){Open=1,LinesideGain=1.3f,CabGain=2.4f};
  int n=480;double crank=0,t=0,sum=0;int c=0;var d=new float[n];
  for(int b=0;b<300;b++){v.Post(new ExhaustDrive{Crank=(float)(crank%1),TurnsPerSecond=(float)turns,Cutoff=(float)cut,Chest=(float)Math.Max(1,chest),Time=t});
   Array.Fill(d,1f);v.Fill(d,1,t);t+=.02;crank+=turns*.02;if(b>=75){foreach(var x in d)sum+=x*(double)x;c+=n;}}
  return Math.Sqrt(sum/c);}
 static (double hp,double rec,double[] lp,double flow,double lpflow) Steady(CompoundSteamCycle c,double rpm,double cut,double reg){
  var r=c.LowPressure.Select(_=>rpm).ToArray();double rev=(cut-.05)/.85;double h=0,q=0,fl=0,lf=0;var l=new double[r.Length];int n=0;
  for(int i=0;i<500;i++){c.Advance(.05,15,BoilerC,reg,rev,rpm,r,0,false,false,.05,.9);if(i<400)continue;n++;h+=c.Hp.Chest.Pressure/1e5;q+=c.Receiver.Pressure/1e5;fl+=c.Hp.Exhaust;lf+=c.LowPressure[0].Exhaust;for(int k=0;k<l.Length;k++)l[k]+=c.LowPressure[k].AdmissionPressure/1e5;}
  return(h/n,q/n,l.Select(x=>x/n).ToArray(),fl/n,lf/n);}
 static void Main(){
  Console.WriteLine("kmh cut reg |STOCK chest exP native synth |MALLET hp lp exP native synthLP synthHP+LP (dB vs stock) hpBeat|ERIE lp native synthLP");
  var cs=(from k in new[]{5.0,15,30,50,70}from x in new[]{(.75,1.0),(.5,1.0),(.3,1.0),(.3,.4),(.15,1.0)}select(k,x.Item1,x.Item2)).ToArray();
  var o=new string[cs.Length];
  Parallel.For(0,cs.Length,new ParallelOptions{MaxDegreeOfParallelism=6},i=>{var(k,cut,reg)=cs[i];
   double st=k/3.6/(2*Math.PI*.712),mt=k/3.6/(2*Math.PI*.6);double b=.5956,hpSw=Math.PI*b*b*S*2;
   var s=Steady(new CompoundSteamCycle(.61,2,S,1,.05,6,1e5,2),st*60,cut,reg);
   var m=Steady(new CompoundSteamCycle(b,.9227,S,1,2.4,6,hpSw),mt*60,cut,reg);
   var e=Steady(new CompoundSteamCycle(b,.6524,S,1,1.2,6,hpSw,2),mt*60,cut,reg);
   double ns=Native(cut*s.hp,st*4),nm=Native(cut*m.lp[0],mt*4),ne=Native(cut*B(e.lp[0]),mt*4),n2=Native(cut*B(m.lp[0]),mt*4);
   double ss=Synth(s.hp,cut,st),sl=Synth(m.lp[0],cut,mt),sh=Synth(m.hp,cut,mt),se=Synth(B(e.lp[0]),cut,mt),s2=Synth(B(m.lp[0]),cut,mt);
   o[i]=$"{k,3} {cut:0.00} {reg:0.0} | stock {ns:0.00} | mallet now {nm:0.00} fixed {n2:0.00} erie fixed {ne:0.00} | synth dB now(LP) {Db(sl/ss),4:0} phantomHP {Db(sh/ss),4:0} fixed mallet {Db(s2/ss),4:0} erie {Db(se/ss),4:0}";});
  foreach(var x in o)Console.WriteLine(x);
  foreach(double k in new[]{15.0,50,90})foreach(double cut in new[]{.3,.9}){double b=.5956,rpm=k/3.6/(2*Math.PI*.6)*60;var c=new CompoundSteamCycle(b,.9227,S,1,2.4,6,Math.PI*b*b*S*2);string t="";double last=0;
   for(int i=0;i<1600;i++){c.Advance(.05,15,BoilerC,i<400?1:0,(cut-.05)/.85,rpm,new[]{rpm},0,false,false,.05,.9);if(i>=400&&Native(cut*B(c.Lp.AdmissionPressure/1e5),rpm/60*4)>.01)last=(i-400)*.05;}
   Console.WriteLine($"regulator shut at {k} km/h cutoff {cut}: last audible beat {last:0.0} s later, LP chest {c.Lp.AdmissionPressure/1e5:0.000} bar");}}}
