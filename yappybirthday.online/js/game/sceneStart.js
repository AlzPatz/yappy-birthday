function sceneStart() {
	this.logic;
	this.main;
}

sceneStart.prototype.init = function(logic, main) {

	this.stage = 0; //0 is the intro, 1 is the talking heads

	this.logic = logic;
	this.main = main;
	this.change_stage = false;
	this.change_scene = false;
	this.talking_heads_stage = 0;

	this.timer = 0.0;
	this.frac_all = 0.0;
	this.frac_section = 0.0;
	this.frac_bgfade = 0.333;
	this.frac_picin = 0.5;
	this.frac_shatter = 1.0;
	this.frac_sub = 0.0;

	var numxdiv = 30;
	this.decimator = new textureDecimator(
										"superbrown_startface",
										true,
										false,
										graphics.camera_x, 
										graphics.camera_y,
										graphics.c_width, 
										graphics.c_height, 
										0.0,
										this.main.depth_start_colourrect,
										numxdiv,
										Math.floor(numxdiv * graphics.c_height / graphics.c_width),
										1.0,1.0,1.0,1.0
										);
	this.decimator.initialiseAnimation(
									"SCALAR_QUAD_OUT",
									"ITERATOR_ROW_FORWARDS",
									"STAGGERING_SPHERICAL_OUT_OVERLAP",
									6,
									"OPACITY_CUBE_OUT",
									0.0,
									1.0,
									"ROTATION_LINEAR",
									1.0,
									1,
									"MOTION_RANDOM_OUT",
									700.0);

	game.sfxControl.trigger("sceneStart_Init");

	//Set up the scrolling picture background
	this.tex_name = "bg_pink_repeat";
	this.width = 800;
	this.height = 600;
	this.hw = 0.5 * this.width;
	this.hh = 0.5 * this.height;
	this.speed = this.logic.main.bg_anim_additional_scroll_speed;
	this.percent = 0.0;
	this.dir = 1.0;

	this.txt_bubble = new speechBubbleIntro(this.logic, this.main);

	this.init_extra();

	this.hasCheer = false;
}

sceneStart.prototype.update = function() {

	switch(this.stage) {
		case 0:

			//Background Colour Fades
			//picture comes up
			//shatters
			//-> pass off to next state
			this.frac_all = this.timer / this.main.start_duration;
			if(this.frac_all < this.frac_bgfade) {
				this.frac_section = this.frac_all / this.frac_bgfade;
				this.update_bgfade();
			} else {
				if(this.frac_all < this.frac_picin){
					if(this.hasCheer == false) {
						sound.play("fanfare");
						this.hasCheer = true;
					}
					this.frac_section = (this.frac_all - this.frac_bgfade) / (this.frac_picin - this.frac_bgfade)
					this.update_pcin();
				}
				else {
					this.frac_section = (this.frac_all - this.frac_picin) / (this.frac_shatter - this.frac_picin);
					this.update_shatter();
				}
			}

			if(this.change_stage) {
				this.stage = 1;
			}

			this.timer += frameTimer.seconds;
			if(this.timer > this.main.start_duration) {
				this.timer = this.main.start_duration;
				this.change_stage = true;
				this.talking_heads_stage = 0;
				this.music_id = sound.play("toejam_1");
			}
		break;
		case 1:
			//This is the talking heads part 
			this.change_scene = this.update_talking_heads();
			if(this.change_scene) {
				this.logic.changeScene(this.logic.scene_game, true);
				//sound.stop("toejam_1");
			}
		break;

	}

	this.update_background();
}

sceneStart.prototype.update_talking_heads = function() {
	switch(this.talking_heads_stage) {
		/*
		CY in
		CY speech : "Hey Brown" / "Are you coming to Yaping's Birthday Party at the Castle?"
		BR in
		BR "GRUMP"
		BR "I forgot to buy a present"
		BR "And now I am too scared to go"
		CY "Oh don't worry brown"
		CY "I am sure she would like to see you anyway"
		CY "You could also try and win some presents?"
		BR "Win Presents?"
		BR "I suppose so..."
		CY "Sure, you can win presents at the archery club"
		CY "Good luck Brown, you Grumpy Idiot"
		OUTRO
		*/
		case 0:
			//Set up frame
			this.talking_heads_stage = 1;
			this.count = 0.0;
			this.frac_th = 0.0;
			return false;
			break; //Uneeded
		case 1:
			//CY in
			this.count += frameTimer.seconds;
			if(this.count >= this.main.duration_th_char_in) {
				this.count = this.main.duration_th_char_in;
			}
			this.frac_th = this.count / this.main.duration_th_char_in;
			this.draw_cy_in(this.frac_th);

			if (this.count == this.main.duration_th_char_in) {
				this.talking_heads_stage = 2;
				this.count = 0.0;
				this.txt_bubble.setup("RIGHT", 4, ["Hey Super Brown!", "Coming to Yaping's Party?", "It's at the Castle", "Everyone is going.."], true);
			}

			return false;
			break; //Uneeded
		case 2:
			//CY speech : "Hey Brown" / "Are you coming to Yaping's Birthday Party at the Castle?"
			this.draw_cy_in(1.0);
			this.count += frameTimer.seconds;
			if(this.count >= this.main.duration_speech_0) {
				this.count = this.main.duration_speech_0;
			}
			this.frac_th = this.count / this.main.duration_speech_0;
			this.txt_bubble.draw(this.frac_th);
			if(this.count == this.main.duration_speech_0) {
				this.talking_heads_stage = 3;
				this.count = 0.0;
			}			
			return false;
			break; //Uneeded
		case 3:
			//BR in
			this.draw_cy_in(1.0);
			this.txt_bubble.draw(1.0);
			this.count += frameTimer.seconds;
			if(this.count >= this.main.duration_th_char_in) {
				this.count = this.main.duration_th_char_in;
			}
			this.frac_th = this.count / this.main.duration_th_char_in;
			this.draw_br_in(this.frac_th);
			if(this.count == this.main.duration_th_char_in) {
				this.talking_heads_stage = 4;
				this.count = 0.0;
				this.txt_bubble.setup("LEFT", 3, ["GRUMP!", "I forgot to buy a present", "and now I am too scared to go"], true);
			}
			return false;
			break; //Uneeded
		case 4:
			/*
			BR "GRUMP"
			BR "I forgot to buy a present"
			BR "And now I am too scared to go"
				*/
			this.draw_cy_in(1.0);
			this.draw_br_in(1.0);
			this.count += frameTimer.seconds;
			if(this.count >= this.main.duration_speech_1) {
				this.count = this.main.duration_speech_1;
			}
			this.frac_th = this.count / this.main.duration_speech_1;
			this.txt_bubble.draw(this.frac_th);
			if(this.count == this.main.duration_speech_1) {
				this.talking_heads_stage = 5;
				this.count = 0.0;
				this.txt_bubble.setup("RIGHT", 4, ["Don't worry brown!", "She would love to see you", "But, you could always try", "and win some presents?"], true);
			}
			return false;
			break;
		case 5:
			/*
			CY "Oh don't worry brown"
			CY "I am sure she would like to see you anyway"
			CY "You could also try and win some presents?"
			*/
			this.draw_cy_in(1.0);
			this.draw_br_in(1.0);
			this.count += frameTimer.seconds;
			if(this.count >= this.main.duration_speech_2) {
				this.count = this.main.duration_speech_2;
			}
			this.frac_th = this.count / this.main.duration_speech_2;
			this.txt_bubble.draw(this.frac_th);
			if(this.count == this.main.duration_speech_2) {
				this.talking_heads_stage = 6;
				this.count = 0.0;
				this.txt_bubble.setup("LEFT", 4, ["Win Presents?", "Seems quite convenient" , "is this a set up?", "Oh, I suppose I could try..."], true);
			}
			return false;
			break;
		case 6:
			/*
			BR "Win Presents?"
			BR "I suppose so..."
			*/
			this.draw_cy_in(1.0);
			this.draw_br_in(1.0);
			this.count += frameTimer.seconds;
			if(this.count >= this.main.duration_speech_3) {
				this.count = this.main.duration_speech_3;
			}
			this.frac_th = this.count / this.main.duration_speech_3;
			this.txt_bubble.draw(this.frac_th);
			if(this.count == this.main.duration_speech_3) {
				this.talking_heads_stage = 7;
				this.count = 0.0;
				this.txt_bubble.setup("RIGHT", 4, ["Sure, you can win presents", "at the archery club", "Good luck Brown", "You Grumpy Idiot!"], true);
			}
			return false;
			break;
		case 7:
			/*
			CY "Sure, you can win presents at the archery club"
			CY "Good luck Brown, you Grumpy Idiot"
			*/
			this.draw_cy_in(1.0);
			this.draw_br_in(1.0);
			this.count += frameTimer.seconds;
			if(this.count >= this.main.duration_speech_4) {
				this.count = this.main.duration_speech_4;
			}
			this.frac_th = this.count / this.main.duration_speech_4;
			this.txt_bubble.draw(this.frac_th);
			if(this.count == this.main.duration_speech_4) {
				this.talking_heads_stage = 8;
				this.count = 0.0;
				sound.fade("toejam_1", 0.9, 0.0, 3000.0);
			}
			return false;
			break;
		case 8:
			//OUTRO
			this.count += frameTimer.seconds;
			if(this.count >= this.main.duration_th_outro) {
				this.count = this.main.duration_th_outro;
			}
			this.frac_th = this.count / this.main.duration_th_outro;

			//Split into two
			if(this.frac_th <= 0.5) {
				this.frac_sub = 1.0 - (this.frac_th / 0.5);
				this.draw_cy_in(this.frac_sub);
				this.draw_br_in(this.frac_sub);
			}
			else {
				//Fade to black, which means fading in a black rect
				this.frac_sub = (this.frac_th - 0.5) / 0.5;
				graphics.requestDraw(false, 
					 false, 
					 "whitepixel", 
					 graphics.camera_x, 
					 graphics.camera_y,
					 graphics.c_width, 
					 graphics.c_height, 
					 0.0, 
					 this.main.depth_start_colourrect, 
					 0.0,
					 0.0,
					 0.0,
					 this.frac_sub,
					 0.0, 
					 0.0,
					 1.0,
					 1.0);
			}

			return this.count == this.main.duration_th_outro;
			break;
		break;
	}
}

sceneStart.prototype.update_bgfade = function() {
	graphics.requestDraw(false, 
		 false, 
		 "whitepixel", 
		 graphics.camera_x, 
		 graphics.camera_y,
		 graphics.c_width, 
		 graphics.c_height, 
		 0.0, 
		 this.main.depth_start_colourrect, 
		 (this.main.start_r + (this.frac_section * (this.main.end_r - this.main.start_r)))/255.0,
		 (this.main.start_g + (this.frac_section * (this.main.end_g - this.main.start_g)))/255.0,
		 (this.main.start_b + (this.frac_section * (this.main.end_b - this.main.start_b)))/255.0,
		 1.0,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);
}

sceneStart.prototype.update_pcin = function() {
	//Currently instant in and hold
	graphics.requestDraw(false, 
	 false, 
	 "superbrown_startface", 
	 graphics.camera_x, 
	 graphics.camera_y,
	 graphics.c_width, 
	 graphics.c_height, 
	 0.0, 
	 this.main.depth_start_colourrect, 
	 1.0, 
	 1.0, 
	 1.0,
	 1.0,
	 0.0, 
	 0.0,
	 1.0,
	 1.0);
}

sceneStart.prototype.update_shatter = function() {
	this.decimator.drawAnimation(this.frac_section);
}

sceneStart.prototype.update_background = function() {
	this.percent += frameTimer.seconds * this.speed;
	if(this.percent > 100.0) {
		this.percent -= 100.0;
	}

	var num_x = Math.floor(this.logic.cameraWorldLeft / this.width);
	var delta_x = this.logic.cameraWorldLeft - (num_x * this.width);
	var sx = this.logic.cameraWorldLeft - delta_x + (this.dir * this.percent * this.width);
	while(sx > this.logic.cameraWorldLeft) {
		sx -= this.width;
	}
	
	var num_y = Math.floor(this.logic.cameraFocus.y / this.height);
	var delta_y = this.logic.cameraWorldBottom - (num_y * this.height);
	var sy = this.logic.cameraWorldBottom - delta_y;
	while(sy > this.logic.cameraWorldBottom) { //no adjust for wrap so should drop in here
		sy -= this.height;
	}

	var x = sx;
	var y = sy;
	while(y <= this.logic.cameraWorldTop) {
		x = sx;
		while(x <= this.logic.cameraWorldRight) {
			graphics.requestDraw(false, 
								 false, 
								 this.tex_name, 
								 x + this.hw, 
								 y + this.hh,
								 this.width, 
								 this.height, 
								 0, 
								 this.logic.main.depth_bg_sky, 
								 1.0, 1.0, 1.0, 1.0, 
								 0.0, 
								 0.0,
								 1.0,
								 1.0);
			x += this.width;
		}
		y += this.height;
	}
}

sceneStart.prototype.init_extra = function() {
	this.sb_width = 262.0;
	this.sb_height = 312.0;
	this.sb_edge_gap = 25.0;


	this.sb_x = -400.0 + this.sb_edge_gap + (0.5 * this.sb_width);
	this.sb_final_y = -300.0 + (0.5 * this.sb_height);
	this.sb_start_y = this.sb_final_y - (1.2 * this.sb_height);

	this.cy_width = 242.0;
	this.cy_height = 336.0;

	this.cy_x = 400.0 - this.sb_edge_gap - (0.5 * this.cy_width);
	this.cy_final_y = -300.0 + (0.5 * this.cy_height);
	this.cy_start_y = this.cy_final_y - (1.2 * this.cy_height);

	this.scaling_function = function(f) {
		return 1.0 - ((1.0 - f) * (1.0 - f)); //QUAD IN
	}
}

sceneStart.prototype.draw_cy_in = function(fraction) {
	var frac = this.scaling_function(fraction);
	var x = this.cy_x;
	var y = this.cy_start_y + (frac * (this.cy_final_y - this.cy_start_y));
	graphics.requestDraw(false, 
		 false, 
		 "cy-introface", 
		 x, 
		 y,
		 this.cy_width, 
		 this.cy_height, 
		 0.0, 
		 this.main.depth_th_heads, 
		 1.0, 
		 1.0, 
		 1.0,
		 1.0,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);
}

sceneStart.prototype.draw_br_in = function(fraction) {
	var frac = this.scaling_function(fraction);	
	var x = this.sb_x;
	var y = this.sb_start_y + (frac * (this.sb_final_y - this.sb_start_y));
	graphics.requestDraw(false, 
		 false, 
		 "sb-introface", 
		 x, 
		 y,
		 this.sb_width, 
		 this.sb_height, 
		 0.0, 
		 this.main.depth_th_heads, 
		 1.0, 
		 1.0, 
		 1.0,
		 1.0,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);
}

