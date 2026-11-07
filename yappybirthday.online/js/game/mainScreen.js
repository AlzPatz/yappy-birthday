function mainScreen(){
	this.debug_show_hitboxes = false;
	//Config Variables all kept here for easy tweaks

	this.target_num_presents = 12; //10;
	this.target_time = 99.0; //60.0;

	this.depth_bg_sky = 0.99;
	this.depth_bg_stars = 0.98;
	this.depth_bg_firework_exhaust = 0.97;
	this.depth_bg_fireworks = 0.78;
	this.depth_bg_platform = 0.9;
	this.depth_character = 0.8;
	this.depth_bow = 0.78;
	this.depth_targets = 0.77;
	this.depth_arrbg_firework_max_scaleow = 0.82;
	this.depth_start_colourrect = 0.2;
	this.depth_th_outroblack = 0.1;
	this.depth_th_bubble = 0.5;
	this.depth_th_heads = 0.6;
	this.depth_th_text = 0.2;

	this.depth_game_heads = 0.3;

	this.depth_landscape = 0.8;
	this.depth_landscape_front = 0.78;
	this.depth_castle = 0.77;
	this.depth_platform = 0.75;
	this.depth_sky = 0.95;
	this.depth_target = 0.74;
	this.depth_game_superbrown = 0.7;
	this.depth_game_superbrown_arm = 0.67;
	this.depth_game_superbrown_bow = 0.69;
	this.depth_game_superbrown_outsidehand = 0.68;
	this.depth_game_superbrown_outsidemiddlearm = 0.671;
	this.depth_game_superbrown_inner_hand = 0.72;
	this.depth_game_arrow_in_bow = 0.685;
	this.depth_game_arrow_in_flight = 0.5;
	this.depth_game_present_in_flight = 0.49;
	this.depth_game_pop = 0.4;
	this.depth_banner = 0.3;
	this.depth_thumb = 0.28;

	this.depth_cannon_base = 0.3;
	this.depth_cannon_wheels = 0.29;

	this.depth_gui_score = 0.2;
	this.depth_game_countdown = 0.3;

	this.depth_buttons = 0.1;

	this.ground_level_y = - 300.0;

	this.bg_anim_additional_scroll_speed = 0.4;
	this.bg_firework_chance = 0.01;
	this.bg_gravity = -9.8;

	this.bg_chance_of_thrust_particle = 0.5;
	this.bg_exhaust_init_speed = 60.0;
	this.bg_exhaust_lifespan_min = 0.2;
	this.bg_exhaust_lifespan_max = 1.0;
	this.bg_exhaust_angle_range = 45.0;
	this.bg_thrust_velocity_dampening = 0.5;
	this.bg_particle_base_size = 2.0;

	this.fireworks_bg_length = 10.0;
	this.fireworks_bg_burntime = 1.8;
	this.fireworks_bg_totaltime = 3.0;
	this.fireworks_bg_pixels2metres = 180.0 / 60.0;

	//SCENE START

	this.start_duration = 5.0;
 	this.start_r = 255.0;
 	this.start_g = 192.0;
 	this.start_b = 203.0;
 	this.end_r = 0.0;
 	this.end_g = 0.0;
 	this.end_b = 0.0;

 	this.duration_th_char_in = 1.5;
 	this.duration_speech_0 =  8.0;
 	this.duration_speech_1 =  6.0;
 	this.duration_speech_2 = 8.0;
 	this.duration_speech_3 = 8.0;
 	this.duration_speech_4 = 8.0;
 	this.duration_th_outro = 1.0;

 	this.th_font_name = "bubblegum_32";
 	this.th_font_size = 32.0;

 	this.th_font_left_r = 0.5;
 	this.th_font_left_g = 0.0;
 	this.th_font_left_b = 0.0;

 	this.th_font_right_r = 0.0;
 	this.th_font_right_g = 0.5;
 	this.th_font_right_b = 0.0;

 	this.th_num_letter_rot = 6;

 	//SCENE GAME

 	this.score_font_name = "bubblegum_64";
 	this.score_font_size = 64.0;

 	this.font_countdown = "bubblegum_64";
 	this.font_size_countdown = 128.0;
 	this.countdown_x = 0.0; 
	this.countdown_y = 64.0; 

	this.font_banner_text = "bubblegum_64";
	this.font_banner_text_size = 52.0;	

 	this.gui_score_low_r = 1.0;
 	this.gui_score_low_g = 0.0;
 	this.gui_score_low_b = 0.0;
 	this.gui_score_low_a = 1.0;

 	this.gui_score_high_r = 1.0;
 	this.gui_score_high_g = 1.0;
 	this.gui_score_high_b = 0.0;
 	this.gui_score_high_a = 1.0;

	this.gui_time_r = 0.0;
 	this.gui_time_g = 1.0;
 	this.gui_time_b = 0.0;
 	this.gui_time_a = 1.0;

 	this.duration_sg_fadein = 5.0;
 	this.sky_scroll_speed = 50.0;
 	this.duration_tutorial_cyin = 1.0;
 	this.duration_tutorial_explain = 6.0;
	this.duration_tutorial_cyout = 1.0;

	this.arrow_length = 80.0;
	this.half_arrow_length = 0.5 * this.arrow_length;
	this.arrow_height = Math.floor(this.arrow_length * (56.0 / 268.0)) + 1.0;
	this.total_draw_time = 2.0;
	this.wait_between_arrows = 0.25;
	this.max_num_arrows = 20.0;

	this.arrow_min_speed = 1.5;
	this.arrow_max_speed = 12.0;
	this.arrow_delta_speed = this.arrow_max_speed - this.arrow_min_speed;

	this.arrow_gravity = -9.8;
	this.present_gravity = 0.5 * this.arrow_gravity;

	this.arrow_lifetime = 8.0;
	this.arrow_fade_life_percentage = 0.1;
	this.pixels_to_metres = 10.0 / 800.0;
	this.metres_to_pixels = 1.0 / this.pixels_to_metres;
	
	this.target_hitbox_width = 20.0;
	this.target_hitbox_height = 66.0;

	this.max_num_hitboxes = 50;	
	this.depth_hitbox_debug = 0.1;

	this.duration_endoftutorial = 3.0;// 0.1;//3.0;
	this.duration_game_start_cy_intro = 12.0;

	this.duration_game_start_countdown = 4.0;

	this.game_max_number_presents = 20;
	this.present_width = 40.0;
	this.present_height = 40.0;
	this.present_fade_speed = 0.5;

	this.probability_of_present = 0.006;

	this.max_num_pops = 30;
	this.pop_dimension = 120.0;
	this.pop_life_time = 0.8;
	this.pop_frac_fading = 0.4;

	//GUI
	this.time_left_x = 450;
	this.time_left_y = 20;
	this.score_x = 20;
	this.score_y = 20;

	this.countdown_r = 0.8;
	this.countdown_g = 0.0;
	this.countdown_b = 0.4;
	this.countdown_a = 1.0;

	this.tut_congrats_frac_banner_in = 0.3;
	this.tut_congrats_frac_text_in = 0.5;

	this.banner_width = 600.0;
	this.banner_height = this.banner_width * (333.0 / 512.0);
	this.banner_pos_x = 0.0;
	this.banner_pos_y = 0.0;

	this.banner_text_r = 0.0;
	this.banner_text_g = 0.0;
	this.banner_text_b = 1.0;
	this.banner_text_a = 1.0;

	this.thumb_width = 128.0;
	this.thumb_height = this.thumb_width * (231.0 / 196.0);

	this.thumb_up_r = 0.0;
	this.thumb_up_g = 1.0;
	this.thumb_up_b = 0.0;
	this.thumb_up_a = 1.0;

	this.thumb_down_r = 1.0;
	this.thumb_down_g = 0.0;
	this.thumb_down_b = 0.0;
	this.thumb_down_a = 1.0;

	this.end_game_time_total = 12.0;
	this.end_game_frac_banner = 0.3;
	this.end_game_frac_cy_in = 0.4;
	this.end_game_frac_talking = 0.8;
	this.end_game_frac_buttons = 1.0;

	this.end_game_time_cy_out = 1.0;

	this.button_restart_win_x = -200.0;
	this.button_heart_x = 0.0;
	this.button_restart_lose_x = 0.0;
	this.button_y = -150.0;	

	this.button_width = 138.0;
	this.button_height = 138.0;

	this.duration_final_restart = 1.0;
	this.duration_heading_to_party = 4.0;
	this.heading_frac_cyout = 0.3;

	this.button_restart_r = 0.0;
	this.button_restart_g = 1.0;
	this.button_restart_b = 0.0;
	this.button_restart_a = 1.0;

	//255-20-147
	this.button_heart_r = 1.0;
	this.button_heart_g = 0.08;
	this.button_heart_b = 0.6;
	this.button_heart_a = 1.0;

	this.target_num_presents;
	this.target_hit_ratio = 0.6;
	this.min_present_spacing_ratio = 0.4;
	this.max_min_spacing = 2.0;
	this.cannon_max_speed = 300.0;
	this.cannon_change_dir_chance = 0.04;
	this.cannon_min_time_between_change_dir = 1.5;
	this.cannon_acc = 900.0;
	this.cannon_min_x = -100.0;
	this.cannon_max_x = 250.0;
	this.present_max_y = 300.0;
	this.present_min_y = 0.0;
}

mainScreen.prototype.initialise = function() { 
	this.first = true;
	graphics.setCameraZoom(1.0);
	this.logic = new logicObject(this);
}

mainScreen.prototype.update = function() {
	if(this.first) {
		//Split out the init to first frame as currently un-needed check that all is loaded first
		this.first = false;
		this.logic.initialise();
	}
	this.logic.update();
}
