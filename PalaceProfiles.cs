using System;
using UnityEngine;
using UnityEngine.Rendering;
using Owlcat.Runtime.Visual.Overrides;
using Owlcat.Runtime.Visual.Overrides.HBAO;

namespace BridgeCustomizer {
 // Active overrides from the peaceful palace and early bridge profiles (1.7.2.2639).
 // I/O = indoor/outdoor, 2/3/4 = Faith/Chaos/Hope. Keep unspecified parameters off.
 internal static class PalaceProfiles {
    static void Curve(VolumeProfile profile,float start,float time,float value,float slope,float end) {
        var master=profile.Add<ColorCurves>(false).master;
        var curve=master.value;
        if(curve.length!=2 || curve.AddKey(time,value)!=1)throw new InvalidOperationException("Unexpected master curve");
        var first=new Keyframe(0,0,start,start);
        var middle=new Keyframe(time,value,slope,slope);
        var last=new Keyframe(1,1,end,end);
        curve.MoveKey(0,ref first);
        curve.MoveKey(1,ref middle);
        curve.MoveKey(2,ref last);
        master.overrideState=true;
    }
    internal static void Fill(VolumeProfile profile,string key) {
        var tonemapping=profile.Add<Tonemapping>(false);
        var colorAdjustments=profile.Add<ColorAdjustments>(false);
        var liftGammaGain=key=="B5"?null:profile.Add<LiftGammaGain>(false);
        var shadowsMidtonesHighlights=profile.Add<ShadowsMidtonesHighlights>(false);
        var vignette=profile.Add<Vignette>(false);
        var filmGrain=profile.Add<FilmGrain>(false);
        var bloomEnhanced=profile.Add<BloomEnhanced>(false);
        var hbao=profile.Add<Hbao>(false);
        var volumetricFog=profile.Add<VolumetricFog>(false);
        tonemapping.mode.Override((TonemappingMode)2);
        tonemapping.neutralBlackIn.Override(0.02f);
        tonemapping.neutralWhiteIn.Override(7.06f);
        tonemapping.neutralBlackOut.Override(0f);
        tonemapping.neutralWhiteOut.Override(12.01f);
        tonemapping.neutralWhiteLevel.Override(6.92f);
        tonemapping.neutralWhiteClip.Override(10f);
        vignette.center.Override(new Vector2(0.5f, 0.5f));
        vignette.smoothness.Override(0.548f);
        vignette.rounded.Override(true);
        filmGrain.type.Override((FilmGrainLookup)1);
        filmGrain.intensity.Override(0.315f);
        filmGrain.response.Override(0.624f);
        filmGrain.texture.Override(null);
        bloomEnhanced.intensity.Override(0.2f);
        bloomEnhanced.threshold.Override(0.8f);
        bloomEnhanced.softKnee.Override(0.285f);
        bloomEnhanced.antiFlicker.Override(true);
        hbao.Quality.Override((Owlcat.Runtime.Visual.Overrides.HBAO.Quality)1);
        hbao.Resolution.Override((Owlcat.Runtime.Visual.Overrides.HBAO.Resolution)0);
        hbao.NoiseType.Override((Owlcat.Runtime.Visual.Overrides.HBAO.NoiseType)1);
        hbao.Radius.Override(1.3f);
        hbao.MaxRadiusPixels.Override(256f);
        hbao.Bias.Override(0.373f);
        hbao.Intensity.Override(1.95f);
        hbao.MaxDistance.Override(81f);
        hbao.DistanceFalloff.Override(63.9f);
        hbao.BaseColor.Override(new Color(0.10186009f, 0.11215935f, 0.1981132f, 1f));
        hbao.ColorBleedingEnabled.Override(true);
        hbao.BlurAmount.Override((Owlcat.Runtime.Visual.Overrides.HBAO.Blur)1);
        hbao.Sharpness.Override(16f);
        hbao.Downsample.Override(false);
        volumetricFog.FogEnabled.Override(true);
        switch(key) {
        case "B5":
            colorAdjustments.saturation.Override(-20f);
            shadowsMidtonesHighlights.shadows.Override(new Vector4(1f, 0.89561456f, 0.949484f, -0.049059693f));
            shadowsMidtonesHighlights.midtones.Override(new Vector4(0.906635f, 0.91048026f, 1f, 0.049059693f));
            vignette.color.Override(new Color(0f, 0f, 0f, 1f));
            vignette.intensity.Override(0.14f);
            bloomEnhanced.radius.Override(6f);
            bloomEnhanced.clamp.Override(3.5f);
            volumetricFog.Anisotropy.Override(0.301f);
            volumetricFog.FogDistanceAttenuation.Override(200f);
            volumetricFog.Albedo.Override(new Color(0.5058824f, 0.61695063f, 1f, 1f));
            volumetricFog.AmbientLightMultiplier.Override(1f);
            volumetricFog.HeightFogEnabled.Override(true);
            volumetricFog.BaseHeight.Override(14f);
            volumetricFog.FogHeight.Override(14f);
            break;
        case "I2":
            colorAdjustments.postExposure.Override(0.2f);
            liftGammaGain.lift.Override(new Vector4(1f, 0.9744656f, 0.9772773f, -0.0003637043f));
            liftGammaGain.gamma.Override(new Vector4(0.9842337f, 1f, 0.9944845f, -0.020408163f));
            shadowsMidtonesHighlights.shadows.Override(new Vector4(0.9775513f, 0.9796186f, 1f, 0.06842242f));
            colorAdjustments.contrast.Override(8f);
            colorAdjustments.saturation.Override(-5.2f);
            shadowsMidtonesHighlights.midtones.Override(new Vector4(1f, 0.9579049f, 0.86602247f, 0.016110767f));
            vignette.color.Override(new Color(0f, 0f, 0f, 1f));
            vignette.intensity.Override(0.208f);
            bloomEnhanced.radius.Override(7f);
            bloomEnhanced.clamp.Override(5f);
            volumetricFog.FogDistanceAttenuation.Override(260f);
            volumetricFog.Albedo.Override(new Color(0.5283019f, 0.4298683f, 0.3314347f, 1f));
            Curve(profile, 1.2535213f, 0.48182088f, 0.5800866f, 1.01511f, 0.7277037f);
            volumetricFog.Anisotropy.Override(0.301f);
            volumetricFog.AmbientLightMultiplier.Override(1f);
            break;
        case "I3":
            colorAdjustments.postExposure.Override(-0.4f);
            liftGammaGain.lift.Override(new Vector4(0.97802836f, 0.9779331f, 1f, -0.0018740959f));
            liftGammaGain.gamma.Override(new Vector4(0.92692935f, 0.9631522f, 1f, 0.091743104f));
            liftGammaGain.gain.Override(new Vector4(0.93779826f, 0.9229461f, 1f, 0.16039301f));
            shadowsMidtonesHighlights.shadows.Override(new Vector4(0.9059416f, 0.90696883f, 1f, 0.045871556f));
            shadowsMidtonesHighlights.midtones.Override(new Vector4(1f, 0.8882626f, 0.85615504f, 0.07199547f));
            volumetricFog.Albedo.Override(new Color(0.3301887f, 0.10746708f, 0.12337581f, 0.89411765f));
            Curve(profile, 1.5152026f, 0.47352025f, 0.5733333f, 1.01511f, 0.69219756f);
            colorAdjustments.saturation.Override(-20f);
            vignette.color.Override(new Color(0.26415092f, 0.008721969f, 0.043146472f, 1f));
            vignette.intensity.Override(0.194f);
            bloomEnhanced.radius.Override(6f);
            volumetricFog.FogDistanceAttenuation.Override(200f);
            bloomEnhanced.clamp.Override(0.8f);
            volumetricFog.Anisotropy.Override(0.301f);
            volumetricFog.AmbientLightMultiplier.Override(1f);
            break;
        case "I4":
            colorAdjustments.postExposure.Override(0.1f);
            liftGammaGain.lift.Override(new Vector4(0.93633306f, 0.988856f, 1f, -0.0018740959f));
            liftGammaGain.gamma.Override(new Vector4(1f, 0.9785986f, 0.97378284f, -0.0118343225f));
            liftGammaGain.gain.Override(new Vector4(1f, 0.96829814f, 0.97803885f, 0.03550296f));
            shadowsMidtonesHighlights.shadows.Override(new Vector4(0.84464955f, 0.9617231f, 1f, 0.060718756f));
            shadowsMidtonesHighlights.midtones.Override(new Vector4(1f, 0.91066736f, 0.86190057f, 0.08610975f));
            bloomEnhanced.radius.Override(5.43f);
            volumetricFog.FogDistanceAttenuation.Override(300f);
            volumetricFog.AmbientLightMultiplier.Override(2f);
            Curve(profile, 2.2326922f, 0.48172757f, 0.5857143f, 1.01511f, 1.3855551f);
            colorAdjustments.contrast.Override(8f);
            colorAdjustments.saturation.Override(-7f);
            vignette.color.Override(new Color(0.5529412f, 0.8070282f, 1f, 1f));
            vignette.intensity.Override(0.266f);
            volumetricFog.Anisotropy.Override(0f);
            volumetricFog.Albedo.Override(new Color(0.7216981f, 0.9204852f, 1f, 1f));
            bloomEnhanced.clamp.Override(0.8f);
            break;
        case "O2":
            colorAdjustments.contrast.Override(8f);
            colorAdjustments.saturation.Override(-5.2f);
            shadowsMidtonesHighlights.midtones.Override(new Vector4(1f, 0.9579049f, 0.86602247f, 0.016110767f));
            vignette.color.Override(new Color(0f, 0f, 0f, 1f));
            vignette.intensity.Override(0.208f);
            bloomEnhanced.radius.Override(7f);
            bloomEnhanced.clamp.Override(5f);
            volumetricFog.FogDistanceAttenuation.Override(260f);
            volumetricFog.Albedo.Override(new Color(0.5283019f, 0.4298683f, 0.3314347f, 1f));
            Curve(profile, 1.2535213f, 0.48182088f, 0.5800866f, 1.01511f, 0.7277037f);
            liftGammaGain.lift.Override(new Vector4(1f, 0.94236684f, 0.94229674f, -0.0003637043f));
            liftGammaGain.gamma.Override(new Vector4(0.99907714f, 1f, 0.9838784f, 0.09625709f));
            shadowsMidtonesHighlights.shadows.Override(new Vector4(0.9775513f, 0.9796186f, 1f, -0.073589414f));
            volumetricFog.Anisotropy.Override(0.301f);
            volumetricFog.AmbientLightMultiplier.Override(1f);
            break;
        case "O3":
            colorAdjustments.saturation.Override(-20f);
            vignette.color.Override(new Color(0.26415092f, 0.008721969f, 0.043146472f, 1f));
            vignette.intensity.Override(0.194f);
            bloomEnhanced.radius.Override(6f);
            volumetricFog.FogDistanceAttenuation.Override(200f);
            liftGammaGain.lift.Override(new Vector4(0.95827067f, 0.9636842f, 1f, -0.0018740959f));
            liftGammaGain.gamma.Override(new Vector4(0.88051736f, 0.9215826f, 1f, -0.034459457f));
            shadowsMidtonesHighlights.shadows.Override(new Vector4(1f, 0.8998922f, 0.94639605f, -0.1153212f));
            volumetricFog.Albedo.Override(new Color(0.1792453f, 0.07017622f, 0.0797437f, 1f));
            bloomEnhanced.clamp.Override(0.8f);
            volumetricFog.Anisotropy.Override(0.301f);
            volumetricFog.AmbientLightMultiplier.Override(1f);
            break;
        case "O4":
            colorAdjustments.contrast.Override(8f);
            colorAdjustments.saturation.Override(-7f);
            vignette.color.Override(new Color(0.5529412f, 0.8070282f, 1f, 1f));
            vignette.intensity.Override(0.266f);
            volumetricFog.Anisotropy.Override(0f);
            volumetricFog.Albedo.Override(new Color(0.7216981f, 0.9204852f, 1f, 1f));
            liftGammaGain.lift.Override(new Vector4(0.9284811f, 0.9861079f, 1f, -0.0018740959f));
            liftGammaGain.gamma.Override(new Vector4(1f, 0.95922905f, 0.95922905f, 0.046311695f));
            shadowsMidtonesHighlights.shadows.Override(new Vector4(0.91177106f, 0.9306398f, 1f, -0.033955794f));
            shadowsMidtonesHighlights.midtones.Override(new Vector4(1f, 0.9404566f, 0.89611894f, 0.015103832f));
            bloomEnhanced.radius.Override(5.79f);
            volumetricFog.FogDistanceAttenuation.Override(320f);
            Curve(profile, 1.482694f, 0.49029127f, 0.59487176f, 1.01511f, 0.56851864f);
            bloomEnhanced.clamp.Override(0.8f);
            volumetricFog.AmbientLightMultiplier.Override(1f);
            break;
        default: throw new ArgumentOutOfRangeException("key");
        }
    }
 }
}
