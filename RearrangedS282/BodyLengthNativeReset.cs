#if B99_ALL_STANDARD
using System;
using Newtonsoft.Json.Linq;

namespace RearrangedS282
{
    // World-load safety net (James, 28 Dec 2026): a saved locomotive whose converted body cannot be
    // restored becomes the native 2-8-2. Wheels and presentation are only fitted later, so at this
    // point just the body, boiler, mass, gadgets and moved bogie pivots can need undoing.
    internal static class BodyLengthNativeReset
    {
        // Returns the saved arrangement's name. gap: how much further back than a native coupling the
        // saved tender or train stands from the native rear coupler (the body's removed coupler shift).
        internal static string Apply(TrainCar car,JObject arrangement,JObject sim,out float gap,out bool done)
        {
            int id=-1;
            try{if(arrangement?["arrangement"]?.Type==JTokenType.Integer)id=(int)arrangement["arrangement"];}
            catch(OverflowException){}
            bool known=WheelArrangement.IsSupportedId(id);
            BodyLengthLayout layout=null;
            if(known&&BodyLengthRecipe.HasPayload(BodyLengthRecipe.Payload(arrangement)))
                Try(car,"body layout",()=>layout=new BodyLengthLayout(id,BodyPhysicsProfile.Delta(id)));
            gap=layout!=null?-layout.CouplingShift:0f;
            // Saved gadgets stand on the converted body: adopt that layout, then map them to stock.
            if(layout!=null)Try(car,"gadgets",()=>BodyLengthGadgets.Set(car,layout,true));
            var body=car.GetComponent<BodyLengthRestoration>();
            done=body==null||Try(car,"body",body.AbandonToStock);
            if(!done){gap=0f;return Name(id,known);}
            if(layout!=null)Try(car,"gadgets",()=>BodyLengthGadgets.Set(car,null));
            Try(car,"boiler",()=>BodyBoilerPhysics.AbandonToStock(car,sim));
            Try(car,"mass",()=>car.GetComponent<BodyMassPhysics>()?.SetEnabled(false));
            // The saved bogie spans are at the moved pivots: adopt those, then return both to stock.
            if(known&&EasyRiderBogiePlacement.UsesMovedPivots(id))
                Try(car,"bogie pivots",()=>
                {
                    EasyRiderBogiePlacement.PrepareForArrangement(car,id,useSavedSpans:true)?.Invoke();
                    EasyRiderBogiePlacement.PrepareForArrangement(car,(int)WheelArrangementType.s282)?.Invoke();
                });
            return Name(id,known);
        }
        private static string Name(int id,bool known)=>known?WheelArrangement.WheelArrangementNames[id]:"unknown arrangement";
        private static bool Try(TrainCar car,string part,Action action)
        {
            try{action();return true;}
            catch(Exception ex){Main.Logger.LogException("Resetting the "+part+" of "+car.ID+" to native failed",ex);return false;}
        }
    }
}
#endif
