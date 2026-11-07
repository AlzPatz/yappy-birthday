function sceneParty() {
	this.logic;
	this.main;

	this.duration_intro_talking = 16.0;
	this.start_of_firework_time = 2.0;
	this.duration_fireworks = 15.0;
	this.keypad_entrytime = 1.0;

	this.hbd_depth = 0.2;

	this.cam_start_x = 0.0;
	this.cam_start_y = 0.0;

	this.fraction_fireworkshappybdaymsg = 0.5;

	this.scaling_function_quadin = function(f) {
		return 1.0 - ((1.0 - f) * (1.0 - f)); //QUAD IN
	}

	this.castle_width = 512.0;
	this.castle_height = this.castle_width * (644.0 / 630.0); 
	this.castle_depth = 0.8;
	this.castle_x = 0.0;
	this.castle_start_y = 600.0;
	this.castle_end_y = -46.0;

	this.castle_end_width = 256.0;
	this.castle_end_height = this.castle_end_width * (644.0 / 630.0);
	this.castle_base_y = this.castle_end_y - (0.5 * this.castle_height);
}

sceneParty.prototype.init = function(logic, main) {
	this.logic = logic;
	this.main = main;

	this.keypad = new keypad(this.logic, this.main);

	this.stage = "intro_talking";
	this.count = 0.0;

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

	graphics.setCameraPos(this.cam_start_x, this.cam_y_start);

	this.txt_bubble = new speechBubbleIntro(this.logic, this.main);
	this.txt_bubble.setup("RIGHT", 2, [ "Hurray! Party Time!", 
									"Happy Birthday Yaping!"], true);
	this.done = false;

	this.scroll = new scroll();
	this.scroll_duration = 80.0;
	this.scroll_final_in = 1.0;
	this.fireworks_length = 25.0;
	this.fireworks_burntime = 1.2;
	this.fireworks_totaltime = 1.9;
	this.fireworks_chance = 0.1;
	this.gravity = -98;
	this.depth_fireworks = this.castle_depth + 0.1;

	this.pixels2metres = 800.0 / 200.0;
	this.particleManager = new particleManager(this.main, this.logic);
	this.particleManager.init(this.pixels2metres, this.gravity);
	this.explosionManager = new explosionManager(this.main, this.logic, this.particleManager);
	this.explosionManager.init(true, this.pixels2metres, this.gravity, 10, 25.0);
	this.fireworks = new fireworkManager(this.main, this.logic, this.particleManager, this.explosionManager);
	this.fireworks.init(
						this.castle_x,
						this.castle_end_y - 100.0,
						-100.0,
						100.0,
						300.0,
						200.0,
						this.pixels2metres, 
						false, 
						this.fireworks_length, 
						this.fireworks_burntime, 
						this.fireworks_totaltime, 
						this.fireworks_chance, 
						this.gravity, 
						this.depth_fireworks
						);

	this.fireworks.explo_min_v = 300.0;
    this.fireworks.explo_max_v = 800.0;

	sound.play("bbboys");
}

sceneParty.prototype.update = function() {
	switch(this.stage) {
		case "intro_talking":
			this.intro_talking();
		break;
		case "start_of_fireworks":
			this.start_of_fireworks();
		break;
		case "fireworks":
			this.fireworks_display();
			this.fireworks.update();
		break;
		case "keypad":
			this.keypad_section();
		break;
		case "final_message":
			this.final_message();
		break;
	}
	this.explosionManager.update();
	this.particleManager.update();
}

sceneParty.prototype.final_message = function() {
	if(this.final_first_start) {
		this.final_first_start = false;
		this.count = 0.0;
		this.final_stage = "init";
	}
	switch(this.final_stage) {
		case "init":
			this.msg_text = "LSecret message redacted-LIt lives encrypted in the port-CLove Alex (and Brown) x"; // REDACTED: original kept outside the repo
			this.final_stage = "display_message";
			this.scroll.setup("scroll",
								0.0,
								0.0,
								600.0,
								450.0,
								100.0,
								this.msg_text,
								"bubblegum_32",
								28.0,
								0.0,
								0.5,
								1.0,
								1.0);
		break;
		case "display_message":
			this.count += frameTimer.seconds;
			if(this.count > this.scroll_duration) {
				this.count = this.scroll_duration;
			}
			var frac = this.count / this.scroll_duration;
			this.scroll.display_scrolling_message(frac);
			if(this.count == this.scroll_duration) {
				this.count = 0.0;
				this.final_stage = "lastlast";
			}
		break;
		case "lastlast":
			this.count += frameTimer.seconds;
			if(this.count > this.scroll_final_in) {
				this.count = this.scroll_final_in;
			}
			var frac = this.count / this.scroll_final_in;
			this.scroll.display_final_message(frac);
		break;
	}
}

sceneParty.prototype.keypad_section = function() {
	switch(this.keypad_stage) {
		case "IN":
			this.count += frameTimer.seconds;
			if(this.count > this.keypad_entrytime) {
				this.count = this.keypad_entrytime;
			}
			var fraction = this.count / this.keypad_entrytime;

			var ff = this.scaling_function_quadin(fraction);
			this.keypad.draw_keypad_background(ff);
			this.keypad.draw_codeentry_background(ff);
			if(this.count == this.keypad_entrytime) {
				this.keypad_stage = "ENTRY";
				this.count = 0.0;
			}
		break
		case "ENTRY":
			this.keypad.draw_keypad_background(1.0);
			this.keypad.draw_codeentry_background(1.0);
			this.keypad.check_input();
			this.keypad.update_animation();
			this.keypad.display_code();
		break;
		case "CHECKING":
			if(this.keypad.input_code == "000000000000") { // REDACTED: real code removed
				this.keypad_stage = "EXIT";
				this.count = 0.0;
				sound.play("cheer");
			} else {
				sound.play("boo");
				this.keypad_stage = "ENTRY";
			}
		break;
		case "EXIT":
			this.count += frameTimer.seconds;
			if(this.count > this.keypad_entrytime) {
				this.count = this.keypad_entrytime;
			}
			var fraction = this.count / this.keypad_entrytime;

			var ff = this.scaling_function_quadin(fraction);
			ff = 1.0 - ff;
			this.keypad.draw_keypad_background(ff);
			this.keypad.draw_codeentry_background(ff);
			if(this.count == this.keypad_entrytime) {
				this.stage = "final_message";
				this.count = 0.0;
				this.final_first_start = true;
			}
		break;
	}
}

sceneParty.prototype.fireworks_display = function() {
	this.count += frameTimer.seconds;
	if(this.count > this.duration_fireworks) {
		this.count = this.duration_fireworks;
	}
	var fraction = this.count / this.duration_fireworks;
	//Do THE FIREWORK DISPLAY (!) -- now running in the back ground..
	//Do the end happy birthday message
	if(fraction > 1.0 - this.fraction_fireworkshappybdaymsg) {
		var fr = (fraction - (1.0 - this.fraction_fireworkshappybdaymsg) ) / this.fraction_fireworkshappybdaymsg;
		var ff;
		if(fr <= 0.2) {
			ff = fr / 0.2;
			ff = this.scaling_function_quadin(ff);
		}
		else if(fr > 0.8) {
			ff = (1.0 - fr) / 0.2;
			ff = this.scaling_function_quadin(ff);
			//ff = 1.0 - ff;
		}
		else {
			ff = 1.0;
		}

		graphics.requestDraw(false, 
		 false, 
		 "hbyap", 
		 0.0, 
		 100.0,
		 600.0, 
		 380.0, 
		 0.0, 
		 this.hbd_depth, 
		 ff,
		 ff,
		 ff,
		 ff,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);
	}


	//Draw castle
	var x = this.castle_x;
	var y = this.castle_base_y + (0.5 * this.castle_end_height);

	graphics.requestDraw(false, 
		 false, 
		 "castle", 
		 x, 
		 y,
		 this.castle_end_width, 
		 this.castle_end_height, 
		 0.0, 
		 this.castle_depth, 
		 1.0,
		 1.0,
		 1.0,
		 1.0,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);

	if(this.count == this.duration_fireworks) {
		this.count = 0.0;
		this.stage = "keypad";
		this.keypad_stage = "IN";
	}
}

sceneParty.prototype.start_of_fireworks = function() {
	this.count += frameTimer.seconds;
	if(this.count > this.start_of_firework_time) {
		this.count = this.start_of_firework_time;
	}
	var fraction = this.count / this.start_of_firework_time;
	//Just scaling the castle
	fraction = this.scaling_function_quadin(fraction);
	var width = this.castle_width + (fraction * (this.castle_end_width - this.castle_width));
	var height = this.castle_height + (fraction * (this.castle_end_height - this.castle_height));
	var x = this.castle_x;
	var y = this.castle_base_y + (0.5 * height);

	//Draw castle
	graphics.requestDraw(false, 
		 false, 
		 "castle", 
		 x, 
		 y,
		 width, 
		 height, 
		 0.0, 
		 this.castle_depth, 
		 1.0,
		 1.0,
		 1.0,
		 1.0,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);

	if(this.count == this.start_of_firework_time) {
		this.stage = "fireworks";
		this.count = 0.0;
	}
}

sceneParty.prototype.intro_talking = function() {
	this.count += frameTimer.seconds;
	if(this.count > this.duration_intro_talking) {
		this.count = this.duration_intro_talking;
	}
	this.fraction = this.count / this.duration_intro_talking;
	if(this.fraction <= 0.1) {
		this.draw_cy_in(this.scaling_function_quadin(this.fraction / 0.1));
	}
	else if(this.fraction <= 0.2) {
		this.txt_bubble.draw((this.fraction - 0.1) / 0.1);
		this.draw_cy_in(1.0);
	}
	else if (this.fraction <= 0.3) {
		if(!this.done) {
			this.txt_bubble.setup("LEFT", 5, [ 	"Happy Birthday Yaping!", 
												"Hope you like your presents!",
												"Let's watch the fireworks!",
												"And maybe you know the code",
												"for the special message??"], true);
			this.done = true;
		}
		this.draw_cy_in(1.0);
		this.draw_br_in(this.scaling_function_quadin((this.fraction - 0.2)/0.1));
	}
	else if (this.fraction < 0.7) {
		this.draw_cy_in(1.0);
		this.draw_br_in(1.0);
		this.txt_bubble.draw((this.fraction - 0.3) / 0.4);
	}
	else if (this.fraction < 0.85) {
		var f = this.fraction - 0.7;
		f /= 0.15;
		f = 1.0 - f;
		f = this.scaling_function_quadin(f);
		this.draw_cy_in(f);
		this.draw_br_in(f);
	}
	else {
		this.count = 0.0;
		this.stage = "start_of_fireworks";
	}

	//Castle
	var fc = this.scaling_function_quadin(this.fraction);
	var y = this.castle_start_y + (fc * (this.castle_end_y - this.castle_start_y));
	graphics.requestDraw(false, 
		 false, 
		 "castle", 
		 this.castle_x, 
		 y,
		 this.castle_width, 
		 this.castle_height, 
		 0.0, 
		 this.castle_depth, 
		 1.0,
		 1.0,
		 1.0,
		 1.0,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);
}

sceneParty.prototype.draw_cy_in = function(fraction) {
	var frac = this.scaling_function_quadin(fraction);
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
		 this.main.depth_game_heads, 
		 1.0, 
		 1.0, 
		 1.0,
		 1.0,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);
}

sceneParty.prototype.draw_br_in = function(fraction) {
	var frac = this.scaling_function_quadin(fraction);	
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
