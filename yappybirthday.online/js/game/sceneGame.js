function sceneGame() {
	this.logic;
	this.main;

	this.landscape;

	this.cam_x = 0.0;
	this.cam_y_start = 200.0;
	this.cam_y_end = 0.0;

	this.last_per = 0;
	this.last_remain = 5;
}

sceneGame.prototype.init = function(logic, main) {
	this.logic = logic;
	this.main = main;

	this.score = 0.0;

	this.stage = "first_intro";
	this.sub_stage = 0;

	this.fraction = 0.0;
	this.count = 0.0;

	this.superbrown = new superbrownObject(this.main, this);
	this.landscape = new landscapeObject(this.main);
	this.sky = new skyObject(main);
	this.castle = new castleObject(main);
	this.level = new levelObject(main);
	this.arrowManager = new arrowManagerObject(this.main, this);
	this.hitboxManager = new hitboxManagerObject(this.main, this);
	this.presentManager = new presentManagerObject(this.main, this);
	this.popManager = new popManagerObject(this.main);
	this.popManager.init(); //Why not, no real need to reset this one
	this.cannon = new cannon(this.main, this.logic, this);
	this.target = new targetObject(this.main, this.logic);
	this.txt_bubble = new speechBubbleIntro(this.logic, this.main);
	this.particleManager = new particleManager(this.main, this.logic);
	this.particleManager.init(50.0 / this.castle.castle_w,  this.main.bg_gravity);
	this.explosionManager = new explosionManager(this.main, this.logic, this.particleManager);
	this.explosionManager.init(false, 50.0 / this.castle.castle_w, this.main.bg_gravity, 10, 10.0);
	this.fireworks = new fireworkManager(this.main, this.logic, this.particleManager, this.explosionManager);
	this.fireworks.init(
						this.castle.castle_x,
						this.castle.castle_y,
						this.castle.castle_x - this.castle.castle_w,
						290.0,
						this.castle.castle_x + this.castle.castle_w,
						this.castle.castle_y + 80.0,
						this.main.fireworks_bg_pixels2metres, 
						true, 
						this.main.fireworks_bg_length, 
						this.main.fireworks_bg_burntime, 
						this.main.fireworks_bg_totaltime, 
						this.main.bg_firework_chance, 
						this.main.bg_gravity, 
						this.main.depth_bg_fireworks
						);

	this.scaling_function_quadin = function(f) {
		return 1.0 - ((1.0 - f) * (1.0 - f)); //QUAD IN
	}

	this.sb_edge_gap = 25.0;
	this.cy_width = 242.0;
	this.cy_height = 336.0;

	this.cy_x = 400.0 - this.sb_edge_gap - (0.5 * this.cy_width);
	this.cy_final_y = -400.0 + (0.5 * this.cy_height);
	this.cy_start_y = this.cy_final_y - (1.2 * this.cy_height);

	this.gui_score_r = this.main.gui_score_low_r;
	this.gui_score_g = this.main.gui_score_low_g;
	this.gui_score_b = this.main.gui_score_low_b;
	this.gui_score_a = this.main.gui_score_low_a;

	this.banner_text = new jumbleText(	this.main, 
										this.logic,
										this.main.font_banner_text,
										this.main.font_banner_text_size,
										"FILLER",
										this.main.banner_pos_x,
										this.main.banner_pos_y + (0.5 * this.main.font_banner_text_size),
										new col4(this.main.banner_text_r, this.main.banner_text_g, this.main.banner_text_b, this.main.banner_text_a)
										);
	this.music_id = sound.play("toejam_2");
}


sceneGame.prototype.finallyLeaveForParty = function(fraction, final) {
	var f = fraction
	f = this.scaling_function_quadin(f);
	f = 1.0 - f;
	graphics.setCameraPos(this.cam_x, this.cam_y_start + (f * (this.cam_y_end - this.cam_y_start)));
	//Fade into black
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
		 fraction,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);
	if(final) {
		sound.fade("toejam_2", 0.9, 0.0, 3000.0);
		this.logic.changeScene(this.logic.scene_party, true);	
	}
}

sceneGame.prototype.update = function() {

	this.superbrown.update();
	this.sky.update();
	this.landscape.update();
	this.castle.update();
	this.level.update();
	this.arrowManager.update();
	this.popManager.update();
	this.fireworks.update();
	this.explosionManager.update();
	this.particleManager.update();
	this.hitboxManager.update();

	switch(this.stage) {
		case "first_intro":
			//Fade back in 
			this.count += frameTimer.seconds;
			if(this.count > this.main.duration_sg_fadein) {
				this.count = this.main.duration_sg_fadein;
			}
			this.fraction = this.count / this.main.duration_sg_fadein;

			graphics.setCameraPos(this.cam_x, this.cam_y_start + (this.scaling_function_quadin(this.fraction) * (this.cam_y_end - this.cam_y_start)));

			//Fade out black
			var f = 1.0 - this.fraction;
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
				 f,
				 0.0, 
				 0.0,
				 1.0,
				 1.0);
									
			if(this.count == this.main.duration_sg_fadein) {
				this.stage = "tutorial_introduction";
				graphics.setCameraPos(this.cam_x, this.cam_y_end);
				this.sub_stage = 0;
				this.count = 0.0;
			}
		break;
		case "tutorial_introduction":
			switch(this.sub_stage) {
				case 0:
					//CNY in
					this.count += frameTimer.seconds;
					if(this.count > this.main.duration_tutorial_cyin) {
						this.count = this.main.duration_tutorial_cyin;
					}
					this.fraction = this.count / this.main.duration_tutorial_cyin;
					this.draw_cy_in(this.fraction);

					if(this.count == this.main.duration_tutorial_cyin) {
						this.sub_stage = 1;
						this.count = 0;
						this.txt_bubble.setup("RIGHT", 7, [ "Welcome to Archery!", 
															"Let's first check your skills", 
															"Try and Hit the target", 
															"Press to aim",
															"Hold for power",
															"Release to Fire!",
															"Tap to Try it..."], true);
					}
				break;
				case 1:
					this.draw_cy_in(1.0);
					this.count += frameTimer.seconds;
					if(this.count > this.main.duration_tutorial_explain) {
						this.count = this.main.duration_tutorial_explain;
					}
					this.fraction = this.count / this.main.duration_tutorial_explain;
					this.txt_bubble.drawNoFadeEnd(this.fraction);
					if(this.fraction == 1.0) {
						if(input.inputListOfMouseButtonsReleased[0]) { 
							sound.play("select");
							this.sub_stage = 2;
							this.count = 0;
						}
					}
				break;
				case 2:
					this.count += frameTimer.seconds;
					if(this.count > this.main.duration_tutorial_cyout) {
						this.count = this.main.duration_tutorial_cyout;
					}
					this.fraction = this.count / this.main.duration_tutorial_cyout;
					this.draw_cy_in(1.0 - this.fraction);
					this.target.draw(this.fraction);
					if(this.count == this.main.duration_tutorial_cyout) {
						this.stage = "tutorial_target_practice";
						this.superbrown.setState("aiming")
						this.hitboxManager.init();

						//Create the target hitbox
						var funcObj = function(param) {
							param.scene.superbrown.setState("still");
							param.scene.stage = "passed_tutorials";
							param.scene.count = 0.0;
							sound.play("keypad_beep");
							sound.play("cheer");
						}
						var paramObj = new Object(); 
						paramObj.scene = this;
						this.hitboxManager.createHitBox_PositionDimensionAngle(	false,
																				true,
																				this.target.x + (0.25 * this.main.target_hitbox_width), 
																				this.target.y + (0.1 * this.target.h), 
																				this.main.target_hitbox_width, 
																				this.main.target_hitbox_height, 
																				0.0,
																				funcObj, 
																				paramObj);

						//Create the ground hitbox
						var funcObj_2 = function(param) {
							//console.log(param.msg);
							sound.play("keypad_beep");
						}
						var paramObj_2 = new Object(); 
						//paramObj_2.msg = "HIT GROUND!";
						this.hitboxManager.createHitBox_PositionDimensionAngle(	true,
																				true,
																				this.level.platform_x,
																				this.level.platform_y - 38.0, 
																				this.level.platform_w, 
																				this.level.platform_h - 50.0, 
																				0.0,
																				funcObj_2, 
																				paramObj_2);
						this.banner_text.setText("Tutorial Passed!");
						var size = graphics.measureString("Tutorial Passed!", this.main.font_banner_text, this.main.font_banner_text_size);
						this.banner_text.x = this.main.banner_pos_x - (0.5 * size);
					}
				break;
			}
		break;
		case "tutorial_target_practice":
			this.target.draw(1.0);
			//Collision Checking Going On Here
			this.checkForAllCollisions();
		break;
		case "passed_tutorials":
			this.count += frameTimer.seconds;
			if(this.count > this.main.duration_endoftutorial) {
				this.count = this.main.duration_endoftutorial;
			}
			this.fraction = this.count / this.main.duration_endoftutorial;
			this.target.draw(1.0 - this.fraction);
			//Nice Congratulations and Shatter ting
			this.drawCongratsForPassingTutorials(this.fraction);
			if(this.count == this.main.duration_endoftutorial) {
				this.count = 0.0;
				this.stage = "game_start";
			}
		break;
		case "game_start":
			//Fired once
			this.stage = "game_start_cy";
			this.count = 0.0;
			this.txt_bubble.setup("RIGHT", 6, [ "OK, you got the skills", 
												"Let's put you to the test", 
												"You need to shoot the presents", 
												"Hit " + this.main.target_num_presents + " presents",
												"In " + this.main.target_time + " seconds",
												"Tap to Begin!"], true);
		break;
		case "game_start_cy":
			//CY comes in and asks you to play
			//Waits for input
			this.count += frameTimer.seconds;
			if(this.count > this.main.duration_game_start_cy_intro) {
				this.count  = this.main.duration_game_start_cy_intro;
			}
			this.fraction = this.count / this.main.duration_game_start_cy_intro;
			if(this.fraction <= 0.2) {
				var frac = this.fraction / 0.2;
				this.draw_cy_in(frac);
			}
			else {
				var fff = (this.fraction - 0.2) / 0.8;
				this.draw_cy_in(1.0);
				this.txt_bubble.drawNoFadeEnd(fff);
			}
			if(this.count == this.main.duration_game_start_cy_intro) {
				if(input.inputListOfMouseButtonsReleased[0]) { 
						sound.play("select");
						this.count = 0.0;
						this.stage = "game_count_down";
				}
			}
		break;
		case "game_count_down":
			this.count += frameTimer.seconds;
			if(this.count > this.main.duration_game_start_countdown) {
				this.count  = this.main.duration_game_start_countdown;
			}
			this.fraction = this.count / this.main.duration_game_start_countdown;
			var fcny = this.fraction;
			if(fcny > 0.5) {
				fcny = 0.5;
			}
			fcny = fcny / 0.5;
			fcny = 1.0 - fcny;
			this.draw_cy_in(fcny);
			this.drawGameCountDown(this.fraction);
			if(this.count == this.main.duration_game_start_countdown) {
				//GAME START!
				this.stage = "game_running";
				this.superbrown.setState("aiming")
				this.hitboxManager.init();
				this.presentManager.reset();
				this.cannon.init();
				this.explosionManager.init(false, 50.0 / this.castle.castle_w, this.main.bg_gravity, 10, 10.0);
				this.particleManager.init(50.0 / this.castle.castle_w,  this.main.bg_gravity);
				//Create the ground hitbox
				var funcObj_3 = function(param) {
					sound.play("keypad_beep");
				}
				var paramObj_3 = new Object(); 
				this.hitboxManager.createHitBox_PositionDimensionAngle(	true,
																		true,
																		this.level.platform_x,
																		this.level.platform_y - 38.0, 
																		this.level.platform_w, 
																		this.level.platform_h - 50.0, 
																		0.0,
																		funcObj_3, 
																		paramObj_3);
				this.count = 0.0;
				this.score = 0;
				this.gui_score_r = this.main.gui_score_low_r;
				this.gui_score_g = this.main.gui_score_low_g;
				this.gui_score_b = this.main.gui_score_low_b;
				this.gui_score_a = this.main.gui_score_low_a;
			}
		break;
		case "game_running":
			this.runGameLogic();
			this.presentCannonLogic();
			this.presentManager.update();
			this.checkForAllCollisions();
		break;
		case "end_game":
			this.runEndGameLogic();
		break;
		case "reset_game":
			this.count += frameTimer.seconds;
			if(this.count > this.main.duration_final_restart) {
				this.count = this.main.duration_final_restart;
			}
			this.fraction = this.count / this.main.duration_final_restart;
			var frac_e = 1.0 - this.scaling_function_quadin(this.fraction);
			this.draw_cy_in(1.0);
			this.drawEndGameButtons(frac_e);
			if(this.count == this.main.duration_final_restart) {
				this.count = 0.0;
				this.stage = "game_count_down";
			}
		break;
		case "heading_to_party":
			this.count += frameTimer.seconds;
			if(this.count > this.main.duration_heading_to_party) {
				this.count = this.main.duration_heading_to_party;
			}
			this.fraction = this.count / this.main.duration_heading_to_party;
			if(this.fraction <= this.main.heading_frac_cyout) {
				var frac_cy = this.fraction / this.main.heading_frac_cyout;
				var frac_cyn = 1.0 - this.scaling_function_quadin(frac_cy);
				this.draw_cy_in(frac_cyn);
				this.drawEndGameButtons(frac_cyn);
			}
			else {
				var frac_h = (this.fraction - this.main.heading_frac_cyout)	/ (1.0 - this.main.heading_frac_cyout);
				var end_here = this.count == this.main.duration_heading_to_party;
				this.finallyLeaveForParty(frac_h, end_here);
			}	
		break;
	}

}

sceneGame.prototype.restartGame = function(previous_win) {
	this.stage = "reset_game";
	this.win_last_time = previous_win;
	this.count = 0.0;
	this.last_per = 0;
	this.last_remain = 5;
}

sceneGame.prototype.gotoCastle = function() {
	this.stage = "heading_to_party";
	this.count = 0.0;
}

sceneGame.prototype.runGameLogic = function() {
	//Countdown Timer
	this.count += frameTimer.seconds;
	if(this.count > this.main.target_time) {
		this.count = this.main.target_time;
	}
	this.timeRemaining = this.main.target_time - this.count;
	//Time Left

	if(this.timeRemaining < 5) {
		if(this.last_remain == Math.floor(this.timeRemaining)) {
			this.last_remain--;
			sound.play("keypad_beep");
		}
	}

	var t = this.timeRemaining.toFixed(1);
	var len = t.length;
	var text = "Time : ";
	if(len == 3) {
	 	text += "0" + this.timeRemaining.toFixed(1);
	}
	else {
		text += this.timeRemaining.toFixed(1);
	}
	//var len = graphics.measureString(text, this.main.score_font_name, this.main.score_font_size);
	graphics.requestDrawGUIString(	text, this.main.score_font_name, 
									this.main.score_font_size, 
									this.main.time_left_x, 
									this.main.time_left_y, 
									this.main.depth_gui_score, 
									"left", 
									this.main.gui_time_r, 
									this.main.gui_time_g, 
									this.main.gui_time_b, 
									this.main.gui_time_a);
	//Score`
	var text_score = "Score : " + this.score.toFixed(0) + "/" + this.main.target_num_presents.toFixed(0);
	//var len = graphics.measureString(text_score, this.main.score_font_name, this.main.score_font_size);
	graphics.requestDrawGUIString(	text_score, this.main.score_font_name, 
									this.main.score_font_size, 
									this.main.score_x, 
									this.main.score_y, 
									this.main.depth_gui_score, 
									"left", 
									this.gui_score_r, 
									this.gui_score_g, 
									this.gui_score_b, 
									this.gui_score_a);

	if(this.timeRemaining == 0.0) {
		this.setUpEndGame();
	}
}

sceneGame.prototype.setUpEndGame = function() {
		this.playedvoice = false;
		this.stage = "end_game";
		this.count = 0.0;
		this.superbrown.setState("still");

		this.game_won = this.score >= this.main.target_num_presents;

		if(this.game_won) {
			sound.play("cheer");
			this.banner_text.setText("Game Won!!!");
		}
		else {
			this.banner_text.setText("You lose :(");
			sound.play("boo");

		}
		var size = graphics.measureString(this.banner_text.text, this.main.font_banner_text, this.main.font_banner_text_size);
		this.banner_text.x = this.main.banner_pos_x - (0.5 * size);

		if(this.game_won) {
			this.txt_bubble.setup("RIGHT", 6, [ "Hey, Great Work Brown!", 
												"You won enough presents", 
												"Will you...",
												"Play again?", 
												"or Party? (Heart)",
												"Tap below..."], false);
		}
		else {
			this.txt_bubble.setup("RIGHT", 5, [ "Oh no, unlucky brown...", 
									"You need to win more presents", 
									"I know you can do it!", 
									"Please try again",
									"Tap below..."], false);
		}

		this.thumb_to_use = "thumb_down";
		this.thumb_r = this.main.thumb_down_r;
		this.thumb_g = this.main.thumb_down_g;
		this.thumb_b = this.main.thumb_down_b;
		this.thumb_a = this.main.thumb_down_a;
		if(this.game_won) {
			this.thumb_to_use = "thumb_up";
			this.thumb_r = this.main.thumb_up_r;
			this.thumb_g = this.main.thumb_up_g;
			this.thumb_b = this.main.thumb_up_b;
			this.thumb_a = this.main.thumb_up_a;
		}
}

sceneGame.prototype.runEndGameLogic = function() {
	//this.drawBanner(frac);
	this.count += frameTimer.seconds;
	if(this.count > this.main.end_game_time_total) {
		this.count = this.main.end_game_time_total;
		//wait at end, no instant skip to next section
	}
	var frac;
	this.fraction = this.count / this.main.end_game_time_total;
	if(this.fraction <= this.main.end_game_frac_banner) {
		frac = this.fraction / this.main.end_game_frac_banner;
		this.drawEndGameBanner(frac);
	}
	else if(this.fraction <= this.main.end_game_frac_cy_in) {
		if(!this.playedvoice) {
			sound.play("talking_cy");
			this.playedvoice = true;
		}
		frac = (this.fraction - this.main.end_game_frac_banner) / (this.main.end_game_frac_cy_in - this.main.end_game_frac_banner);
		frac = this.scaling_function_quadin(frac);
		this.draw_cy_in(frac);
	}
	else if(this.fraction <= this.main.end_game_frac_talking) {
		frac = (this.fraction - this.main.end_game_frac_cy_in) / (this.main.end_game_frac_talking - this.main.end_game_frac_cy_in);
		this.draw_cy_in(1.0);
		this.txt_bubble.drawNoFadeEnd(frac);
	}
	else if(this.fraction <= this.main.end_game_frac_buttons) {
		frac = (this.fraction - this.main.end_game_frac_talking) / (this.main.end_game_frac_buttons - this.main.end_game_frac_talking);
		this.draw_cy_in(1.0);
		this.txt_bubble.drawNoFadeEnd(1.0);
		this.drawEndGameButtons(this.scaling_function_quadin(frac));
	}

	if(this.count == this.main.end_game_time_total) {
		//Waiting for click so check
		this.checkEndGameButtons();
	}
}

sceneGame.prototype.drawEndGameButtons = function(fraction) {
	if(this.game_won) {
		graphics.requestDraw(false, 
			false, 
		 	"button_restart", 
			this.main.button_restart_win_x, 
		 	this.main.button_y,
		 	this.main.button_width, 
		 	this.main.button_height, 
		 	0.0, 
		 	this.main.depth_buttons, 
		 	fraction * this.main.button_restart_r, 
		 	fraction * this.main.button_restart_g, 
		 	fraction * this.main.button_restart_b,
		 	fraction * this.main.button_restart_a,
		 	0.0, 
		 	0.0,
		 	1.0,
		 	1.0);

		graphics.requestDraw(false, 
			false, 
		 	"button_heart", 
			this.main.button_heart_x, 
		 	this.main.button_y,
		 	this.main.button_width, 
		 	this.main.button_height, 
		 	0.0, 
		 	this.main.depth_buttons, 
		 	fraction * this.main.button_heart_r, 
		 	fraction * this.main.button_heart_g, 
		 	fraction * this.main.button_heart_b,
		 	fraction * this.main.button_heart_a,
		 	0.0, 
		 	0.0,
		 	1.0,
		 	1.0);
	}
	else {
		graphics.requestDraw(false, 
			false, 
		 	"button_restart", 
			this.main.button_restart_lose_x, 
		 	this.main.button_y,
		 	this.main.button_width, 
		 	this.main.button_height, 
		 	0.0, 
		 	this.main.depth_buttons, 
		 	fraction * this.main.button_restart_r, 
		 	fraction * this.main.button_restart_g, 
		 	fraction * this.main.button_restart_b,
		 	fraction * this.main.button_restart_a,
		 	0.0, 
		 	0.0,
		 	1.0,
		 	1.0);
	}
}

sceneGame.prototype.checkEndGameButtons = function(fraction) {
	if(input.inputListOfMouseButtonsReleased[0]) { 
		if(input.inputMouse_isOverCanvas) {
			var x = this.main.logic.cameraWorldLeft + (graphics.camera_zoom * input.inputMouseX_Canvas);
			var y = this.main.logic.cameraWorldTop - (graphics.camera_zoom * input.inputMouseY_Canvas);
			if(this.game_won) {
				//Restart
				if(	x > this.main.button_restart_win_x - (0.5 * this.main.button_width) &&
					x < this.main.button_restart_win_x + (0.5 * this.main.button_width) &&
					y > this.main.button_y - (0.5 * this.main.button_height) &&
					y < this.main.button_y + (0.5 * this.main.button_height)) {
					//RESTART
					this.restartGame(this.game_won);
					sound.play("select");
				}
				if(	x > this.main.button_heart_x - (0.5 * this.main.button_width) &&
					x < this.main.button_heart_x + (0.5 * this.main.button_width) &&
					y > this.main.button_y - (0.5 * this.main.button_height) &&
					y < this.main.button_y + (0.5 * this.main.button_height)) {
					//GO TO CASTLE
					this.gotoCastle();
					sound.play("select");
				}
			}	
			else {
				if(	x > this.main.button_restart_lose_x - (0.5 * this.main.button_width) &&
					x < this.main.button_restart_lose_x + (0.5 * this.main.button_width) &&
					y > this.main.button_y - (0.5 * this.main.button_height) &&
					y < this.main.button_y + (0.5 * this.main.button_height)) {
					//RESTART
					this.restartGame(this.game_won);
					sound.play("select");
				}
			}
		}	
	}
}

sceneGame.prototype.checkForAllCollisions = function() {
	for(var arrow = 0; arrow < this.main.max_num_arrows; arrow++) {
		var arr = this.arrowManager.arrows[arrow]; 
		if(arr.active && !arr.frozen && arr.canCollide) {
			for(var hitbox = 0; hitbox < this.main.max_num_hitboxes; hitbox++) {
				var hbx = this.hitboxManager.hitboxes[hitbox];
				if(hbx.active) {
					if(this.hitboxManager.checkArrowHitBoxCollision(arr, hbx)) {
					//if(this.hitboxManager.checkPointInsideHitbox(arr.tip_x, arr.tip_y, hbx)) {
						if(hbx.sticky) {
							arr.isFrozen = true;
							arr.canCollide = false;
						}
					}
				}
			}
		}
	}
}

sceneGame.prototype.processPresentHit = function(present, x, y) {
	this.popManager.createPop(x, y);
	this.hitboxManager.deregisterHitBox(present.hitbox_index);
	this.presentManager.destroyPresent(present);
	this.score += 1;
	if(this.score ==  this.main.target_num_presents) {
		this.gui_score_r = this.main.gui_score_high_r;
		this.gui_score_g = this.main.gui_score_high_g;
		this.gui_score_b = this.main.gui_score_high_b;
		this.gui_score_a = this.main.gui_score_high_a;
	}
}

sceneGame.prototype.draw_cy_in = function(fraction) {
	var frac = this.scaling_function_quadin(fraction);
	var x = this.cy_x;
	var y = this.logic.cameraWorldBottom  + 400.0 + this.cy_start_y + (frac * (this.cy_final_y - this.cy_start_y));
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

sceneGame.prototype.drawBanner = function(opacity) {
	graphics.requestDraw(false, 
		 	 false, 
			 "banner", 
			 this.main.banner_pos_x, 
			 this.main.banner_pos_y,
			 this.main.banner_width, 
			 this.main.banner_height, 
			 0.0, 
			 this.main.depth_banner, 
			 opacity, 
			 opacity, 
			 opacity,
			 opacity,
			 0.0, 
			 0.0,
			 1.0,
			 1.0);
}

sceneGame.prototype.drawCongratsForPassingTutorials = function(fraction) {
	//Banner and Thumb Up in
	//Then Message Ontop
	//Fade out
	var frac;
	if(fraction <= this.main.tut_congrats_frac_banner_in) {
		frac = fraction / this.main.tut_congrats_frac_banner_in;
		frac = this.scaling_function_quadin(frac);
		//DRAW BANNER
		this.drawBanner(frac);
	} 
	else if(fraction > 1.0 - this.main.tut_congrats_frac_banner_in) {
		frac = fraction - (1.0 - this.main.tut_congrats_frac_banner_in);
		frac /= this.main.tut_congrats_frac_banner_in;
		frac = 1.0 - frac;
		frac = this.scaling_function_quadin(frac);
		//DRAW BANNER
		this.drawBanner(frac);
	}
	else {
		frac = (fraction - this.main.tut_congrats_frac_banner_in) / (1.0 - (2.0 * this.main.tut_congrats_frac_banner_in));
		if(frac <= this.main.tut_congrats_frac_text_in) {
			frac = frac / this.main.tut_congrats_frac_text_in;
			//DRAW TEXT
			this.banner_text.draw(frac);
		}	
		else {
			this.banner_text.draw(1.0);
		}
		graphics.requestDraw(false, 
		 	 false, 
			 "banner", 
			 this.main.banner_pos_x, 
			 this.main.banner_pos_y,
			 this.main.banner_width, 
			 this.main.banner_height, 
			 0.0, 
			 this.main.depth_banner, 
			 1.0, 
			 1.0, 
			 1.0,
			 1.0,
			 0.0, 
			 0.0,
			 1.0,
			 1.0);

		//DRAW THUMB
		graphics.requestDraw(false, 
		 	 false, 
			 "thumb_up", 
			 this.main.banner_pos_x, 
			 this.main.banner_pos_y,
			 this.main.thumb_width, 
			 this.main.thumb_height, 
			 0.0, 
			 this.main.depth_thumb, 
			 this.main.thumb_up_r, 
			 this.main.thumb_up_g,
			 this.main.thumb_up_b,
			 this.main.thumb_up_a,
			 0.0, 
			 0.0,
			 1.0,
			 1.0);
	}
}

sceneGame.prototype.drawEndGameBanner = function(fraction) {
	//Dupe code, but lazy and quick just to cut and paste and modfy than generic it
	var frac;
	if(fraction <= this.main.tut_congrats_frac_banner_in) { //ie this isnt tutorial butt fuck it
		frac = fraction / this.main.tut_congrats_frac_banner_in;
		frac = this.scaling_function_quadin(frac);
		//DRAW BANNER
		this.drawBanner(frac);
	} 
	else if(fraction > 1.0 - this.main.tut_congrats_frac_banner_in) {
		frac = fraction - (1.0 - this.main.tut_congrats_frac_banner_in);
		frac /= this.main.tut_congrats_frac_banner_in;
		frac = 1.0 - frac;
		frac = this.scaling_function_quadin(frac);
		//DRAW BANNER
		this.drawBanner(frac);
	}
	else {
		frac = (fraction - this.main.tut_congrats_frac_banner_in) / (1.0 - (2.0 * this.main.tut_congrats_frac_banner_in));
		if(frac <= this.main.tut_congrats_frac_text_in) {
			frac = frac / this.main.tut_congrats_frac_text_in;
			//DRAW TEXT
			this.banner_text.draw(frac);
		}	
		else {
			this.banner_text.draw(1.0);
		}
		graphics.requestDraw(false, 
		 	 false, 
			 "banner", 
			 this.main.banner_pos_x, 
			 this.main.banner_pos_y,
			 this.main.banner_width, 
			 this.main.banner_height, 
			 0.0, 
			 this.main.depth_banner, 
			 1.0, 
			 1.0, 
			 1.0,
			 1.0,
			 0.0, 
			 0.0,
			 1.0,
			 1.0);

		//DRAW THUMB
		graphics.requestDraw(false, 
		 	 false, 
			 this.thumb_to_use , 
			 this.main.banner_pos_x, 
			 this.main.banner_pos_y,
			 this.main.thumb_width, 
			 this.main.thumb_height, 
			 0.0, 
			 this.main.depth_thumb, 
			 this.thumb_r , 
			 this.thumb_g,
			 this.thumb_b,
			 this.thumb_a,
			 0.0, 
			 0.0,
			 1.0,
			 1.0);
	}
}


sceneGame.prototype.drawGameCountDown = function(fraction) {
	//Simple 3...2...1

	var del = 0.25;
	var per = Math.floor(fraction / del);
	if(per == 4) {
		per = 3;
	}
	if(this.last_per == per) {
		this.last_per++;
		sound.play("keypad_beep");
		this.haveperred
	}
	var frac = (fraction - (per * del)) / del;
	//0, 1, 2, 3
	switch(per) {
		case 0:
		case 1:
		case 2:
			//first two thirds as full, then scale down
			frac = 1.0 - frac;
			frac *= 3.0;
			if(frac > 1.0) {
				frac = 1.0;
			} else {
				frac = this.scaling_function_quadin(frac);
			}
			graphics.requestDrawString(	false, 
										(3 - per).toFixed(0), 
										this.main.font_countdown,
										this.main.font_size_countdown, 
										this.main.countdown_x, 
										this.main.countdown_y, 
										this.main.depth_game_countdown, 
										"centre", 
										this.main.countdown_r * frac, 
										this.main.countdown_g * frac, 
										this.main.countdown_b * frac, 
										this.main.countdown_a * frac
										);
		break; 
		case 3:
			var num_flashes = 4;
			var angletotal = num_flashes * Math.PI * 2.0;
			var frac = Math.sin(angletotal * frac);
			frac = (frac + 1.0) * 0.5;
			graphics.requestDrawString(	false, 
							"PLAY!", 
							this.main.font_countdown,
							this.main.font_size_countdown, 
							this.main.countdown_x, 
							this.main.countdown_y, 
							this.main.depth_game_countdown, 
							"centre", 
							this.main.countdown_r * frac, 
							this.main.countdown_g * frac, 
							this.main.countdown_b * frac, 
							this.main.countdown_a * frac
							);
		break;
	}
}

sceneGame.prototype.presentCannonLogic = function() {
	this.cannon.update();
}
