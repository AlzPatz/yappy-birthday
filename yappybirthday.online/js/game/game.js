function gameObject() {
	this.screen = "clicktoplay";	
	this.sfxControl;	
	this.screen_main;
}

gameObject.prototype.loadAssets = function() {
	//All game assets

	//Fonts
	loadFont("bubblegum_16", "assets/fonts/bubblegum_16", 16.0, 256.0, 1);
	loadFont("bubblegum_32", "assets/fonts/bubblegum_32", 32.0, 256.0, 1);
	loadFont("bubblegum_64", "assets/fonts/bubblegum_64", 64.0, 256.0, 3);
	loadFont("bubblegum_96", "assets/fonts/bubblegum_96", 96.0, 256.0, 6);

	//Textures
	loadTexture("bg_pink_repeat", "assets/textures/bg_pink_repeat.png");
	loadTexture("bg_particle", "assets/textures/thrust_particle.png");
	loadTexture("superbrown_startface", "assets/textures/superbrown_startface.png");
	loadTexture("sb-introface", "assets/textures/sb-intro-faceandneck.png");
	loadTexture("cy-introface", "assets/textures/cy-intro-faceandneck.png");
	loadTexture("speechbubble", "assets/textures/speech-bubble.png");
	loadTexture("landscape", "assets/textures/landscape.png");
	loadTexture("landscape-front", "assets/textures/landscape_front.png");
	loadTexture("platform", "assets/textures/platform-grass.png");
	loadTexture("castle", "assets/textures/castle-large.png");
	loadTexture("sky", "assets/textures/sky.png");
	loadTexture("target", "assets/textures/target.png");
	loadTexture("sb-body", "assets/textures/sb-game-body.png");
	loadTexture("sb-shoulder", "assets/textures/sb-shoulder.png");
	loadTexture("sb-arm", "assets/textures/sb-arm-middle.png");
	loadTexture("sb-hand-blank", "assets/textures/sb-game-hand-right-none.png");
	loadTexture("sb-hand-fingers", "assets/textures/sb-game-hand-right-fingers.png");
	loadTexture("bow", "assets/textures/sb-game-bow.png");
	loadTexture("arrow", "assets/textures/game-arrow.png");
	loadTexture("pop", "assets/textures/pop.png");
	loadTexture("present_0", "assets/textures/present-blue.png");
	loadTexture("present_1", "assets/textures/present-green.png");
	loadTexture("present_2", "assets/textures/present-purple.png");
	loadTexture("banner", "assets/textures/banner512_333.png");
	loadTexture("thumb_up", "assets/textures/thumb_up.png");
	loadTexture("thumb_down", "assets/textures/thumb_down.png");
	loadTexture("button_restart", "assets/textures/button_restart.png");
	loadTexture("button_heart", "assets/textures/button_heart.png");
	loadTexture("keypad", "assets/textures/keypad.png");
	loadTexture("keypad_light", "assets/textures/keypad_light.png");
	loadTexture("code", "assets/textures/code_entry.png");
	loadTexture("hbyap", "assets/textures/happybirthdayyap.png");
	loadTexture("scroll", "assets/textures/scroll.png");
	loadTexture("cannon_base", "assets/textures/cannon_base.png");
	loadTexture("cannon_wheel", "assets/textures/cannon_wheel.png");
	loadTexture("cannon_eject", "assets/textures/cannon_eject.png");
	loadTexture("firework", "assets/textures/firework-new.png");
	loadTexture("star-small", "assets/textures/star-smallblank.png");
	loadTexture("star-large", "assets/textures/star-face.png");

	//Music     
	loadSound("toejam_1", ["assets/audio/music/toejam_1.mp3"], true, 0.8, false, undefined, undefined);
	loadSound("toejam_2", ["assets/audio/music/toejam_2.mp3"], true, 0.8, false, undefined, undefined);
	loadSound("bbboys", ["assets/audio/music/bbboys.mp3"], true, 0.7, false, undefined, undefined);

	//SFX
	loadSound("bow_release", ["assets/audio/fx/bow_release.wav"], false, 1.0, false, undefined, undefined);
	loadSound("cannon", ["assets/audio/fx/cannon.wav"], false, 0.9, false, undefined, undefined);
	loadSound("cheer", ["assets/audio/fx/cheer.wav"], false, 0.9, false, undefined, undefined);
	loadSound("boo", ["assets/audio/fx/boo.wav"], false, 0.9, false, undefined, undefined);
	loadSound("fanfare", ["assets/audio/fx/fanfare.wav"], false, 0.9, false, undefined, undefined);
	loadSound("firework_launch", ["assets/audio/fx/firework_launch.wav"], false, 0.6, false, undefined, undefined);
	loadSound("firework_pop_1", ["assets/audio/fx/firework_pop_1.wav"], false, 0.6, false, undefined, undefined);
	loadSound("firework_pop_2", ["assets/audio/fx/firework_pop_2.wav"], false, 0.6, false, undefined, undefined);
	loadSound("firework_launch_quiet", ["assets/audio/fx/firework_launch.wav"], false, 0.2, false, undefined, undefined);
	loadSound("firework_pop_1_quiet", ["assets/audio/fx/firework_pop_1.wav"], false, 0.2, false, undefined, undefined);
	loadSound("firework_pop_2_quiet", ["assets/audio/fx/firework_pop_2.wav"], false, 0.2, false, undefined, undefined);
	loadSound("keypad_beep", ["assets/audio/fx/keypad_beep.mp3"], false, 1.0, false, undefined, undefined);
	loadSound("pop", ["assets/audio/fx/pop.wav"], false, 1.0, false, undefined, undefined);
	loadSound("select", ["assets/audio/fx/select.wav"], false, 0.9, false, undefined, undefined);
	loadSound("talking_brown", ["assets/audio/fx/talking_brown.wav"], false, 0.8, false, undefined, undefined);
	loadSound("talking_cy", ["assets/audio/fx/talking_cy.wav"], false, 0.8, false, undefined, undefined);
	loadSound("wood_hit", ["assets/audio/fx/wood_hit.wav"], false, 0.9, false, undefined, undefined);
}

gameObject.prototype.initialise = function() {
	//Runs after load
	this.sfxControl = new effectsController(graphics.sfx);
	this.screen_main = new mainScreen();
	this.sfxControl.trigger("program_Start");
}

gameObject.prototype.update = function() {
	switch(this.screen) {
		case "clicktoplay":
			graphics.requestDraw(false,//WHY CAN'T I GET THIS TO LOOK NORMAL??? 
			 false, 
			 "whitepixel", 
			 graphics.camera_x, 
			 graphics.camera_y,
			 graphics.c_width, 
			 graphics.c_height, 
			 0.0, 
			 0.2, 
			 this.screen_main.start_r / 255.0,
			 this.screen_main.start_g / 255.0,
			 this.screen_main.start_b / 255.0,
			 1.0,
			 0.0, 
			 0.0,
			 1.0,
			 1.0);
			graphics.requestDrawGUIString(	"Tap to Start", 
											"bubblegum_96", 
											96, 
											0.5 * graphics.c_width, 
											(0.5 * graphics.c_height) - 68.0, 
											0.1, 
											"centre", 
											1.0, 1.0, 0.0, 1.0);
			if(input.inputListOfMouseButtonsReleased[0]) { 
				this.screen = "main";
				this.screen_main.initialise();
			}
		break;
		case "main":
			this.screen_main.update();
		break;
	}
}
