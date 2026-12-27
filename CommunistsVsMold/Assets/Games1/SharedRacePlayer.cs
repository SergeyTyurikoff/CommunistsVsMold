using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Kommunisty.Games1
{
    public sealed partial class SlicePlayer
    {
#if ENABLE_INPUT_SYSTEM
        SharedRaceInput SharedInput(bool second,Gamepad pad){
            var keyboard=Keyboard.current;
            bool Held(Key key)=>keyboard!=null&&keyboard[key].isPressed;
            bool Pulse(Key key)=>keyboard!=null&&keyboard[key].wasPressedThisFrame;
            bool right=Held(second?Key.RightArrow:Key.D)||(second&&Held(Key.Numpad6));
            bool left=Held(second?Key.LeftArrow:Key.A)||(second&&Held(Key.Numpad4));
            int axis=(right?1:0)-(left?1:0);
            bool jump=Pulse(second?Key.UpArrow:Key.W)||Pulse(second?Key.Enter:Key.Space);
            bool strike=Held(second?Key.RightCtrl:Key.F),run=Held(second?Key.RightShift:Key.LeftShift);
            if(second){
                jump|=Pulse(Key.Numpad8);
                strike|=Held(Key.Numpad0);
                run|=Held(Key.NumpadEnter);
            }
            if(pad!=null&&pad.added){
                float x=pad.leftStick.ReadValue().x;
                if(axis==0)axis=pad.dpad.right.isPressed||x>.35f?1:pad.dpad.left.isPressed||x<-.35f?-1:0;
                jump|=pad.buttonSouth.wasPressedThisFrame;strike|=pad.rightTrigger.isPressed||pad.buttonWest.isPressed;
                run|=pad.rightShoulder.isPressed;
            }
            return new SharedRaceInput{Axis=axis,Jump=jump,Strike=strike,Run=run};
        }
#endif
        void BeginSquareAudio(){
#if ENABLE_INPUT_SYSTEM
            competitionPad1=Gamepad.all.Count>0?Gamepad.all[0]:null;
            competitionPad2=Gamepad.all.Count>1?Gamepad.all[1]:null;
#endif
            voice.Stop();effects.Stop();music.Stop();playingScore=spoken=null;
            music.volume=session.Volume*.01f*session.MusicVolume*.01f*.56f;
            effects.volume=session.Volume*.01f*session.EffectsVolume*.01f;
            music.clip=Resources.Load<AudioClip>("g1_metal_fault");
            if(music.clip)music.Play();
        }
        void SquareCue(string cue,float gain){
            if(!clips.TryGetValue(cue,out var clip))clips[cue]=clip=Resources.Load<AudioClip>(cue);
            if(clip)effects.PlayOneShot(clip,gain);
        }
        void UpdateSharedRace(){
#if ENABLE_INPUT_SYSTEM
            var keyboard=Keyboard.current;
            bool Start(Gamepad pad)=>pad!=null&&pad.added&&pad.startButton.wasPressedThisFrame;
            if(SharedRace.Square&&keyboard!=null&&keyboard.tabKey.wasPressedThisFrame){
                music.Stop();effects.Stop();session.LeaveSquare();
                waitNeutral=true;renderFrame=null;return;
            }
            if(SharedRace.Ended){
                if((keyboard!=null&&keyboard.f2Key.wasPressedThisFrame)||Start(competitionPad1)||Start(competitionPad2))
                {
                    if(SharedRace.Square){session.RestartSquare();BeginSquareAudio();}
                    else session=GameSession.StartSharedRace(competitionData);
                }
                return;
            }
            if((keyboard!=null&&keyboard.escapeKey.wasPressedThisFrame)||Start(competitionPad1)||Start(competitionPad2)){
                SharedRace.Paused=!SharedRace.Paused;
                if(SharedRace.Square){
                    if(SharedRace.Paused){music.Pause();effects.Stop();}else music.UnPause();
                }
                return;
            }
            var w=SharedRace;
            int shots=w.Shots,slams=w.Slams,deaths=w.Defeated;
            w.Step(Time.unscaledDeltaTime,SharedInput(false,competitionPad1),SharedInput(true,competitionPad2));
            if(!w.Square)return;
            if(w.Shots!=shots)SquareCue("g1_pistol",.35f);
            if(w.Slams!=slams)SquareCue("g1_fx_fist",.86f);
            if(w.Defeated!=deaths)SquareCue("g1_fx_splat",.52f);
#endif
        }
    }
}
