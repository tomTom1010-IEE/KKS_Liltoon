using System;
using System.Collections.Generic;
using UnityEngine;

namespace LilToon.KK
{
    public enum SlotDefault { White, Black, Gray }
    public enum GateKind { Toggle, Positive, ModeX }

    // This is the ABI between the KK sampling include and the CPU cache.
    // The ShaderLab properties retain their public names and independent ST.
    public sealed class Slot
    {
        public readonly string Name;
        public readonly bool Scalar, Clamp;
        public readonly SlotDefault Default;
        public readonly string Gate;
        public readonly string DetailGate;
        public readonly GateKind DetailKind;
        internal readonly int Id;
        public Slot(string name, bool scalar, bool clamp, SlotDefault fallback, string gate=null,
                    string detail=null, GateKind kind=GateKind.Positive)
        {
            Name = name; Scalar = scalar; Clamp = clamp; Default = fallback;
            Id = Shader.PropertyToID(name); Gate=gate;
            DetailGate=detail;DetailKind=kind;
        }
    }

    public sealed class Layout
    {
        public const int MaxPages = 8;
        public const int MaxSlots = 64;
        public const string Marker = "_LTKKLayout";
        public const string LiquidMarker = "_LTKKLiquidDefaults";
        public const int MainKey=56201, SkinKey=56202;
        public const string PagePrefix = "_LTKKPage";
        public const string IndexPrefix = "_LTKKIndex";
        public readonly int Key;
        public readonly string Name;
        internal readonly Slot[] Slots;
        internal readonly int[] Switches;
        internal readonly GateKind[] Kinds;
        internal readonly ulong[] SwitchMask;
        public readonly ulong All;
        public int Count { get { return Slots.Length; } }
        public Slot this[int i] { get { return Slots[i]; } }
        public Layout(int key, string name, params Slot[] slots)
        {
            if(key <= 0 || key > 16777215 || slots == null || slots.Length == 0 || slots.Length > MaxSlots)
                throw new ArgumentException("Invalid layout");
            Key = key; Name = name; Slots = (Slot[])slots.Clone();
            All=ulong.MaxValue>>(64-Count);
            var switches=new List<int>();
            var gates=new List<ulong>();
            var kinds=new List<GateKind>();
            for(int i=0; i<Count; ++i) {
                if(Slots[i]==null || string.IsNullOrEmpty(Slots[i].Name) || Slots[i].Name[0]!='_')
                    throw new ArgumentException("Missing public property name");
                for(int j=0; j<i; ++j)if(Slots[i].Id==Slots[j].Id)
                    throw new ArgumentException("Duplicate slot "+Slots[i].Name);
                for(int g=0;g<2;g++){
                    string gate=g==0?Slots[i].Gate:Slots[i].DetailGate;
                    if(string.IsNullOrEmpty(gate))continue;
                    int id=Shader.PropertyToID(gate);
                    GateKind kind=g==0?GateKind.Toggle:Slots[i].DetailKind;
                    int pos=switches.IndexOf(id);
                    if(pos<0){pos=switches.Count;switches.Add(id);gates.Add(0);kinds.Add(kind);}
                    if(kinds[pos]!=kind)throw new ArgumentException("Conflicting switch semantics "+gate);
                    gates[pos]|=1UL<<i;
                }
            }
            if(switches.Count>64)throw new ArgumentException("Too many material switches");
            Switches=switches.ToArray();SwitchMask=gates.ToArray();Kinds=kinds.ToArray();
        }
        internal bool MatchesProperties(Material m)
        {
            for(int i=0;i<MaxPages;i++)if(!m.HasProperty(PagePrefix+i))return false;
            for(int i=0;i<Count;i++) {
                if(!m.HasProperty(Slots[i].Id))return false;
                if(i%4==0 && !m.HasProperty(IndexPrefix+i/4))return false;
            }
            return true;
        }
        internal bool Accepts(Material m)
        {
            return m.HasProperty(Marker) && m.GetFloat(Marker)==Key && MatchesProperties(m);
        }
    }

    public static class Catalog
    {
        static Slot Color(string name, bool clamp=false, SlotDefault fallback=SlotDefault.White,string gate=null,string strength=null)
        {
            return new Slot("_"+name,false,clamp,fallback,gate,strength);
        }
        static Slot Red(string name, bool clamp=true, SlotDefault fallback=SlotDefault.White,string gate=null,string dissolve=null)
        {
            return new Slot("_"+name,true,clamp,fallback,gate,dissolve,GateKind.ModeX);
        }
        // Never collapse multichannel masks (notably ShadowStrengthMask SDF,
        // MatCapBlendMask, and the two body channels of Skin's AlphaMask).
        // Preserve the primary silhouette and both body visibility channels
        // from the first frame, even before the material has been discovered.
        public static bool DirectMain(string slot)
        {
            switch(slot){
                case "_Main2ndTex":case "_Main3rdTex":
                case "_EmissionMap":case "_AlphaMask":
                case "_ShadowStrengthMask":case "_ShadowBorderMask":
                case "_MatCapTex":case "_MainColorAdjustMask":return true;
                default:return false;
            }
        }
        public static Layout Main(bool skin)
        {
            var selected=new List<Slot>(Candidates(skin));
            if(!skin)selected.RemoveAll(s=>DirectMain(s.Name));
            return new Layout(skin ? Layout.SkinKey : Layout.MainKey,skin ? "Skin" : "Main",selected.ToArray());
        }
        public static Slot[] Candidates(bool skin)
        {
            const string second="_UseMain2ndTex",third="_UseMain3rdTex",em="_UseEmission",em2="_UseEmission2nd",
                shadow="_UseShadow",reflection="_UseReflection",mat="_UseMatCap",mat2="_UseMatCap2nd",
                glitter="_UseGlitter",aniso="_UseAnisotropy",d="_DissolveParams",
                d2="_Main2ndDissolveParams",d3="_Main3rdDissolveParams";
            var all = new List<Slot> {
                Color("Main2ndTex",gate:second), Color("Main3rdTex",gate:third), Color("Emission2ndMap",gate:em2),
                Color("BacklightColorTex",gate:"_UseBacklight"), Color("ReflectionColorTex",gate:reflection),
                Color("RimColorTex",gate:"_UseRim"), Color("GlitterColorTex",gate:glitter),
                Color("ShadowColorTex",false,SlotDefault.Black,shadow),
                Color("Shadow2ndColorTex",false,SlotDefault.Black,shadow), Color("Shadow3rdColorTex",false,SlotDefault.Black,shadow),
                Color("MainGradationTex",true,strength:"_MainGradationStrength"),
                Color("EmissionGradTex",true,gate:em,strength:"_EmissionUseGrad"),
                Color("Emission2ndGradTex",true,gate:em2,strength:"_Emission2ndUseGrad"),
                Color("ShadowStrengthMask",true,gate:shadow), Color("ShadowBorderMask",true,gate:shadow),
                Color("ShadowBlurMask",true,gate:shadow),
                Color("MatCapTex",true,gate:mat), Color("MatCap2ndTex",true,gate:mat2), Color("MatCapBlendMask",true,gate:mat),
                Color("MatCap2ndBlendMask",true,gate:mat2), Color("GlitterShapeTex",true,gate:glitter),
                Color("EmissionBlendMask",true,gate:em), Color("Emission2ndBlendMask",true,gate:em2),
                Red("MainColorAdjustMask"), Red("Main2ndBlendMask",gate:second), Red("Main3rdBlendMask",gate:third),
                Red("Main2ndDissolveMask",gate:second,dissolve:d2), Red("Main3rdDissolveMask",gate:third,dissolve:d3),
                Red("RimShadeMask",gate:"_UseRimShade"),
                Red("AnisotropyScaleMask",gate:aniso), Red("AnisotropyShiftNoiseMask",false,gate:aniso),
                // Refraction and Gem use roughness even with reflection off.
                Red("SmoothnessTex",false), Red("MetallicGlossMap",false,gate:reflection),
                Red("ParallaxMap",false,SlotDefault.Gray,"_UseParallax"),
                Red("Main2ndDissolveNoiseMask",false,SlotDefault.Gray,second,d2),
                Red("Main3rdDissolveNoiseMask",false,SlotDefault.Gray,third,d3),
                Red("DissolveMask",dissolve:d), Red("DissolveNoiseMask",false,SlotDefault.Gray,dissolve:d)
            };
            if(skin) {
                all.Add(new Slot("_KKSFaceGradeMap",true,true,SlotDefault.Gray,shadow,"_KKSFaceGradeMode",GateKind.Toggle));
                all.Add(Color("EmissionMask",true,SlotDefault.Black,em));
                all.Add(Color("LiquidPatternTex",false,SlotDefault.Black,strength:"_UseLiquidCustomTextures"));
            }
            else {
                all.Add(Color("EmissionMap",gate:em));
                all.Add(Red("Bump2ndScaleMask",gate:"_UseBump2ndMap"));
                all.Add(Red("AlphaMask",gate:"_AlphaMaskMode"));
            }
            return all.ToArray();
        }
    }
}
