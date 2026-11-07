function superbrownObject(main, scene) {
	this.main = main;
	this.scene = scene;

	this.enabled = true;
	this.state = "still";
	this.opacity = 1.0;

	this.body_x = -340.0; 
	this.body_y = -168.0;
	this.body_w = 71.0; 
	this.body_h = 142.0; 

	this.temp = 0.0;
	this.dir = 1;

	this.comp_rotate_centre_x = -358.0;
	this.comp_rotate_centre_y = -180.0;

	this.min_angle = 67.5;
	this.max_angle = 155.5;

	this.angle = 90;
	this.arm_height = 18.0;
	this.shoulder_length = 8.0;
	this.hand_length = this.shoulder_length;

	this.bow_w = 30.0;
	this.bow_h = 75.0;

	this.length_to_bow = 56.0;
	this.max_arm_length = this.length_to_bow - (0.5 * this.bow_w) + (0.5 * this.hand_length);
	this.min_arm_point_as_fraction = 0.55;

	this.inner_shoulder_x = this.comp_rotate_centre_x + 30.0;
	this.inner_shoulder_y = this.comp_rotate_centre_y + 6.0;

	this.isDrawing = false;
	this.draw_count = 0.0;
	this.draw_percentage = 0.0;

	this.bow_scalar = function(f) {
		return 1.0 - ((1.0 - f) * (1.0 - f)); //QUAD IN
	}

	this.first_fire_frame = false;
	this.wait_count = 0.0;
}

superbrownObject.prototype.setState = function(state) {
	switch(state) {
		case "still":
			this.state = "still";
		break;
		case "aiming":
			//Could do some set up code here if needed
			this.state = "aiming";
		break;
		case "firing":
			//Dont even use this, this is for outside really, fire comes inside
			this.state = "firing";
		break;
	}
}

superbrownObject.prototype.update = function() {
	if(!this.enabled) {
		return;
	}

	//Draw Body
	graphics.requestDraw(false, 
		false, 
		"sb-body", 
		this.body_x, 
		this.body_y,
		this.body_w, 
		this.body_h, 
		0.0, 
		this.main.depth_game_superbrown, 
		this.opacity,
		this.opacity,
		this.opacity,
		this.opacity,
		0.0, 
		0.0,
		1.0,
		1.0);

	switch(this.state) {
		case "still":
			this.drawArmsAndBow(100.0, 1.0, true);
		break;
		case "aiming":
			this.calculatePointerAngles();
			var frac = 0.0;
			this.draw_percentage = 1.0;

			if(this.isDrawing) {
				this.draw_count += frameTimer.seconds;
				if(this.draw_count > this.main.total_draw_time) {
					this.draw_count = this.main.total_draw_time;
				}
				frac = this.draw_count / this.main.total_draw_time;
			}

			if(frac <= 0.5) {
				//Drawing out
				var ff = frac;
				ff *= 2.0;
				ff = this.bow_scalar(ff);
				ff = 1.0 - ff;
				this.draw_percentage = ff;
			}
			else {
				var fg = frac - 0.5;
				fg *= 2.0;
				fg = this.bow_scalar(fg);
				this.draw_percentage = fg;
			}

			this.drawArmsAndBow(this.angle, this.draw_percentage, true);

			//Check for fire
			if(this.isDrawing && input.inputListOfMouseButtonsReleased[0]) {
				this.state = "firing";
				this.first_fire_frame = true;
				this.wait_count = 0.0;
			}

			if(!this.isDrawing && input.inputListOfMouseButtonsPressed[0]) {
				//Drawing is started
				this.isDrawing = true;
				this.draw_count = 0.0;
			}
		break;
		case "firing":
			this.drawArmsAndBow(this.angle, this.draw_percentage, false);

			if(this.first_fire_frame) {
				this.first_fire_frame = false;
				this.scene.arrowManager.fireArrow(	1.0 - this.draw_percentage,
													this.arrow_middle_pos.x,
													this.arrow_middle_pos.y,
													this.unit.x,
													this.unit.y
													);
				sound.play("bow_release");
			}

			this.wait_count += frameTimer.seconds;
			if(this.wait_count > this.main.wait_between_arrows) {
				this.isDrawing = false;
				this.state = "aiming";
			}
		break;
	}
}

superbrownObject.prototype.calculatePointerAngles = function() {
	if(input.inputMouse_isOverCanvas) {
		var pointer_in_game_x = this.main.logic.cameraWorldLeft + (graphics.camera_zoom * input.inputMouseX_Canvas);
		var pointer_in_game_y = this.main.logic.cameraWorldTop - (graphics.camera_zoom * input.inputMouseY_Canvas);

		var delta_x = pointer_in_game_x - this.comp_rotate_centre_x;
		var delta_y = pointer_in_game_y - this.comp_rotate_centre_y;
		var len = Math.sqrt((delta_x * delta_x) + (delta_y * delta_y));
		var nx = delta_x / len;
		var ny = delta_y / len;

		this.angle = 90 + (Math.atan2(ny, nx) * (180.0 / Math.PI));	

		//Limit
		if(this.angle > this.max_angle) {
			this.angle = this.max_angle;
		}
		if(this.angle < this.min_angle) {
			this.angle = this.min_angle;
		}
	}
}

superbrownObject.prototype.drawArmsAndBow = function(angle, fraction, isArrow) {
	//Draw Shoulder
	graphics.requestDraw(false,
							false,
							"sb-shoulder",
							this.comp_rotate_centre_x,
							this.comp_rotate_centre_y,
							this.shoulder_length, 
							this.arm_height,
							angle - 90,
							this.main.depth_game_superbrown_arm,
							this.opacity,
							this.opacity,
							this.opacity,
							this.opacity,
							0.0,
							0.0,
							1.0,
							1.0
							);


	//Draw Bow
	this.unit = new vec2(0.0, 1.0);
	this.unit.rotateSelf((angle + 180.0) * (Math.PI / 180.0));
	this.bow_position = new vec2(this.comp_rotate_centre_x, this.comp_rotate_centre_y);
	this.bow_position.addSelf(new vec2(this.unit.x * this.length_to_bow, this.unit.y * this.length_to_bow));

	graphics.requestDraw(false,
							false,
							"bow",
							this.bow_position.x,
							this.bow_position.y,
							this.bow_w, 
							this.bow_h,
							angle - 90,
							this.main.depth_game_superbrown_bow,
							this.opacity,
							this.opacity,
							this.opacity,
							this.opacity,
							0.0,
							0.0,
							1.0,
							1.0
							);


	var arm_min_len = this.min_arm_point_as_fraction * this.max_arm_length;
	var additional = this.max_arm_length - arm_min_len;
	var arm_current_length = arm_min_len + (fraction * additional);

	var arm_middle_length = arm_current_length - (0.5 * this.shoulder_length) - this.hand_length;
	var dis_to_middle_hand = (0.5 * this.shoulder_length) + arm_middle_length + (0.5 * this.hand_length);

	//Draw Right/Outer Hand
	this.outer_hand_pos = new vec2(this.comp_rotate_centre_x, this.comp_rotate_centre_y);
	this.outer_hand_pos.addSelf(new vec2(this.unit.x * dis_to_middle_hand, this.unit.y * dis_to_middle_hand));
	graphics.requestDraw(false,
						false,
						"sb-hand-fingers",
						this.outer_hand_pos.x,
						this.outer_hand_pos.y,
						this.hand_length, 
						this.arm_height,
						angle - 90,
						this.main.depth_game_superbrown_outsidehand,
						this.opacity,
						this.opacity,
						this.opacity,
						this.opacity,
						0.0,
						0.0,
						1.0,
						1.0
						);

	//Draw Right/Outer Middle of Arm
	this.outer_arm_middle_pos = new vec2(this.comp_rotate_centre_x, this.comp_rotate_centre_y);
	var dis_middle_middle = (0.5 * this.shoulder_length) + (0.5 * arm_middle_length);
	this.outer_arm_middle_pos.addSelf(new vec2(this.unit.x * dis_middle_middle, this.unit.y * dis_middle_middle));
	graphics.requestDraw(false,
						false,
						"sb-arm",
						this.outer_arm_middle_pos.x,
						this.outer_arm_middle_pos.y,
						arm_middle_length, 
						this.arm_height,
						angle - 90,
						this.main.depth_game_superbrown_outsidemiddlearm,
						this.opacity,
						this.opacity,
						this.opacity,
						this.opacity,
						0.0,
						0.0,
						1.0,
						1.0
						);

	//Set up the inside arm...
	this.target_inner_hand = new vec2(this.bow_position.x, this.bow_position.y);
	this.target_inner_hand.addSelf(new vec2(this.unit.x * (0.5 * this.bow_w), this.unit.y * (0.5 * this.bow_w)));

	//Get inner angles
	var delta_x = this.target_inner_hand.x - this.inner_shoulder_x;
	var delta_y = this.target_inner_hand.y - this.inner_shoulder_y;
	var len = Math.sqrt((delta_x * delta_x) + (delta_y * delta_y));
	var nx = delta_x / len;
	var ny = delta_y / len;
	var inner_angle = 90 + (Math.atan2(ny, nx) * (180.0 / Math.PI));	
	this.inner_unit = new vec2(0.0, 1.0);
	this.inner_unit.rotateSelf((inner_angle + 180.0) * (Math.PI / 180.0));

	//Draw the Inner Hand
	graphics.requestDraw(false,
						false,
						"sb-hand-fingers",
						this.target_inner_hand.x,
						this.target_inner_hand.y,
						this.hand_length, 
						this.arm_height,
						inner_angle - 90,
						this.main.depth_game_superbrown_inner_hand,
						this.opacity,
						this.opacity,
						this.opacity,
						this.opacity,
						0.0,
						0.0,
						1.0,
						1.0
						);

	var len_inner_arm = len - (0.5 * this.hand_length);
	this.inner_arm_middle_pos = new vec2(this.inner_shoulder_x, this.inner_shoulder_y);
	this.inner_arm_middle_pos.addSelf(new vec2(this.inner_unit.x * (0.5 * len_inner_arm), this.inner_unit.y * (0.5 * len_inner_arm)));
	//Draw inner arm
	graphics.requestDraw(false,
					false,
					"sb-arm",
					this.inner_arm_middle_pos.x,
					this.inner_arm_middle_pos.y,
					len_inner_arm, 
					this.arm_height,
					inner_angle - 90,
					this.main.depth_game_superbrown_inner_hand,
					this.opacity,
					this.opacity,
					this.opacity,
					this.opacity,
					0.0,
					0.0,
					1.0,
					1.0
					);

	if(isArrow) {
		//We need to draw the arrow and also need to store the last position and details of the arrow so that any shooting code can just pick it up
		this.arrow_middle_pos = new vec2(this.outer_hand_pos.x, this.outer_hand_pos.y);
		this.arrow_middle_pos.addSelf(new vec2(this.unit.x * 0.5 * this.main.arrow_length, this.unit.y * 0.5 * this.main.arrow_length));
		graphics.requestDraw(false,
				false,
				"arrow",
				this.arrow_middle_pos.x,
				this.arrow_middle_pos.y,
				this.main.arrow_length, 
				this.main.arrow_height,
				angle - 90,
				this.main.depth_game_arrow_in_bow,
				this.opacity,
				this.opacity,
				this.opacity,
				this.opacity,
				0.0,
				0.0,
				1.0,
				1.0
				);
	}
}
