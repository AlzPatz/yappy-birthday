function keypad(logic, main) {
	this.logic = logic;
	this.main = main;
        this.tex_base = "keypad";
        this.tex_overlay = "keypad_light";

        this.codeentry_x = 0.0;
        this.codeentry_y = 174.0;
        this.codeentry_w = 398.0
        this.codeentry_h = 135.0;

        this.depth_entry = 0.2;
        this.depth_code_text = 0.1;
        this.depth_code_light = 0.1;

        this.decay_speed = 1.0;

        this.font_name = "bubblegum_32";
        this.font_size = 32.0;

        this.x = 0.0;
        this.y = -50.0;
        this.w = 258.0;
        this.h = 289.0;
        this.num_rows = 4;
        this.num_cols = 3;
        this.num_buttons = this.num_rows * this.num_cols;
        this.x0 = [0.1, 0.4, 0.64];
        this.x1 = [0.36, 0.61, 0.9];
        this.y0 = [0.1, 0.3, 0.52, 0.73];
        this.y1 = [0.27, 0.49, 0.71, 1.0];

        this.vals = [[1, 2, 3],[4, 5, 6],[7, 8, 9],[-2, 0, -1] ];

        this.tl_x = this.x - (0.5 * this.w);
        this.tl_y = this.y + (0.5 * this.h);

        this.buttons = [];
        for(var y = 0; y < this.num_rows; y++) {
        	for(var x = 0; x < this.num_cols; x++) {
	      		var b = (y * this.num_cols) + x;
	        	this.buttons[b] = new Object();
	        	this.buttons[b].opacity = 0.0;
	        	this.buttons[b].px0 = this.tl_x + (this.x0[x] * this.w);
	        	this.buttons[b].px1 = this.tl_x + (this.x1[x] * this.w);
	        	this.buttons[b].py0 = this.tl_y - (this.y0[y] * this.h);
	        	this.buttons[b].py1 = this.tl_y - (this.y1[y] * this.h);
	        	this.buttons[b].val = this.vals[y][x];
	        	this.buttons[b].tx0 = this.x0[x];
	        	this.buttons[b].tx1 = this.x1[x];
	        	this.buttons[b].ty0 = this.y0[y];
	        	this.buttons[b].ty1 = this.y1[y];
	        	this.buttons[b].x = 0.5 * (this.buttons[b].px0 + this.buttons[b].px1);
	        	this.buttons[b].y = 0.5 * (this.buttons[b].py0 + this.buttons[b].py1);
				this.buttons[b].w = this.buttons[b].px1 - this.buttons[b].px0;
	        	this.buttons[b].h = this.buttons[b].py0 - this.buttons[b].py1;
	        }
	    }
        this.input_code = "";
}

keypad.prototype.check_input = function() {
		if(input.inputListOfMouseButtonsReleased[0]) { 
			if(input.inputMouse_isOverCanvas) {
				var x = this.main.logic.cameraWorldLeft + (graphics.camera_zoom * input.inputMouseX_Canvas);
				var y = this.main.logic.cameraWorldTop - (graphics.camera_zoom * input.inputMouseY_Canvas);
				for(var b = 0; b < this.num_buttons; b++) {
					if(x > this.buttons[b].px0 && x < this.buttons[b].px1 && y < this.buttons[b].py0 && y > this.buttons[b].py1) {
						var val = this.buttons[b].val;
						if(val == -2) {
							//Remove digit
							if(this.input_code.length > 0) {
								this.input_code = this.input_code.substring(0, this.input_code.length - 1);
							}
							sound.play("keypad_beep");

						}
						else if (val == -1) {
							//Submit
							this.logic.scene.keypad_stage = "CHECKING";
							sound.play("select");
						}
						else {
							this.input_code += val.toFixed(0);
							this.buttons[b].opacity = 1.0;
							sound.play("keypad_beep");
						}
					}
				}
			}
		}
}

keypad.prototype.update_animation = function() {
	for(var b = 0; b < this.num_buttons; b++) {
		if(this.buttons[b].opacity > 0.0) {
			this.buttons[b].opacity -= frameTimer.seconds * this.decay_speed;
			if(this.buttons[b].opacity < 0.0) {
				this.buttons[b].opacity = 0.0;
			}
		}
		graphics.requestDraw(false, 
			 false, 
			 "keypad_light", 
			 this.buttons[b].x, 
			 this.buttons[b].y,
			 this.buttons[b].w, 
			 this.buttons[b].h, 
			 0.0, 
			 this.depth_code_light, 
			 this.buttons[b].opacity,
			 this.buttons[b].opacity,
			 this.buttons[b].opacity,
			 this.buttons[b].opacity,
			 this.buttons[b].tx0, 
			 this.buttons[b].ty0,
			 this.buttons[b].tx1, 
			 this.buttons[b].ty1
			 );
	}

}

keypad.prototype.display_code = function() {
	if(this.input_code != "") {
			graphics.requestDrawString(	false, 
								this.input_code, 
								this.font_name,
								this.font_size,
								this.codeentry_x,
								this.codeentry_y, 
								this.depth_code_text, 
								"centre", 
								1.0, 
								1.0, 
								1.0, 
								1.0
								);
	}
}

keypad.prototype.draw_codeentry_background = function(opacity) {
	graphics.requestDraw(false, 
		 false, 
		 "code", 
		 this.codeentry_x, 
		 this.codeentry_y,
		 this.codeentry_w, 
		 this.codeentry_h, 
		 0.0, 
		 this.depth_entry, 
		 opacity,
		 opacity,
		 opacity,
		 opacity,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);
}

keypad.prototype.draw_keypad_background = function(opacity) {
	graphics.requestDraw(false, 
		 false, 
		 "keypad", 
		 this.x, 
		 this.y,
		 this.w, 
		 this.h, 
		 0.0, 
		 this.depth_entry, 
		 opacity,
		 opacity,
		 opacity,
		 opacity,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);
}
