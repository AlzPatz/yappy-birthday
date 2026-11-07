function speechBubbleIntro(logic, main) {
	this.logic = logic;
	this.main = main;

	this.bubble_w = 610.0;
	this.bubble_h = 300.0;

	this.bubble_y = 288 - (0.5 * this.bubble_h);

	this.bubble_left_x = -400.0 + 185.0 + (0.5 * this.bubble_w);
	this.bubble_right_x = -400.0 + 20.0 + (0.5 * this.bubble_w);

	this.text_y = 300.0 - 135.0 + (0.5 * this.main.th_font_size);
	this.text_width_approx = 280.0; //Unused will just manual one line

	this.side = "";

	this.fraction_bubble_fade = 0.05;
	this.fraction_line_is_persistent = 0.4;
}

speechBubbleIntro.prototype.setup = function(side, num, text_array, talk) {
	this.side = side;

	this.num_lines = num;

	this.lines = [];
	for(var i = 0 ; i < this.num_lines; i++) {
		this.lines[i] = new Object();
		this.lines[i].text = text_array[i];
		var r;
		var g;
		var b;
		switch(side) {
			case "LEFT":
				r = this.main.th_font_left_r;
				g = this.main.th_font_left_g;
				b = this.main.th_font_left_b;
				if(talk)
				sound.play("talking_brown");
			break;
			case "RIGHT":
				r = this.main.th_font_right_r;
				g = this.main.th_font_right_g;
				b = this.main.th_font_right_b;
				if(talk)
				sound.play("talking_cy");
			break;
		}
		this.lines[i].length = graphics.measureString(this.lines[i].text, this.main.th_font_name, this.main.th_font_size);
		switch(side) {
			case "LEFT":
				this.lines[i].x = this.bubble_left_x - (0.5 * this.lines[i].length);
			break;
			case "RIGHT":
				this.lines[i].x = this.bubble_right_x - (0.5 * this.lines[i].length);
			break;
		}
		this.lines[i].y = this.text_y;
		this.lines[i].jumble = new jumbleText(	this.main, 
												this.logic, 
												this.main.th_font_name, 
												this.main.th_font_size, 
												this.lines[i].text,
												this.lines[i].x,
												this.lines[i].y,
												new col4(r, g, b, 1.0));
	}
}

speechBubbleIntro.prototype.draw_jumble_text = function(fraction) {
	var frac_per = 1.0 / this.num_lines;
	var index = Math.floor(fraction / frac_per);
	if(index == this.num_lines) {
		index--; //this just stops the fail and wrap over at 1.0
	}
	var frac_segment = (fraction - (index * frac_per)) / frac_per;
	var end_cut = 1.0 - this.fraction_line_is_persistent;

	if(frac_segment > end_cut) {
		//Draw 100%
		this.lines[index].jumble.draw(1.0);
	}
	else {
		var final_frac = frac_segment / (1.0 - this.fraction_line_is_persistent);
		this.lines[index].jumble.draw(final_frac);
	}
} 

speechBubbleIntro.prototype.draw = function(fraction) {
	if(fraction <= this.fraction_bubble_fade) {
		this.draw_bubble(fraction / this.fraction_bubble_fade);
	}
	else if (fraction > 1.0 - this.fraction_bubble_fade) {
		this.draw_bubble(1.0 - ((fraction - (1.0 - this.fraction_bubble_fade))/ this.fraction_bubble_fade));
	}
	else {
		this.draw_bubble(1.0);
		var frac = (fraction - this.fraction_bubble_fade) / (1.0 - (2.0 * this.fraction_bubble_fade));
		this.draw_jumble_text(frac);
	}
}

speechBubbleIntro.prototype.drawNoFadeEnd = function(fraction) {
	if(fraction <= this.fraction_bubble_fade) {
		this.draw_bubble(fraction / this.fraction_bubble_fade);
	}
	else {
		this.draw_bubble(1.0);
		var frac = (fraction - this.fraction_bubble_fade) / (1.0 - this.fraction_bubble_fade);
		this.draw_jumble_text(frac);
	}
}


speechBubbleIntro.prototype.draw_bubble = function(fraction) { 
	switch(this.side) {
		case "LEFT":
			graphics.requestDraw(false,
				 	false, 
				 	"speechbubble", 
					this.bubble_left_x, 
					this.bubble_y,
				 	this.bubble_w,
				 	this.bubble_h,
				 	0.0, 
				 	this.main.depth_th_bubble, 
				 	fraction,
				 	fraction,
				 	fraction,
				 	fraction,
				 	0.0, 
				 	0.0,
				 	1.0,
				 	1.0);
		break;
		case "RIGHT":
			graphics.requestDraw(false,
				 	false, 
				 	"speechbubble", 
					this.bubble_right_x, 
					this.bubble_y,
				 	this.bubble_w,
				 	this.bubble_h,
				 	0.0, 
				 	this.main.depth_th_bubble, 
				 	fraction,
				 	fraction,
				 	fraction,
				 	fraction,
				 	1.0, 
				 	0.0,
				 	0.0,
				 	1.0);
		break;
	}
}
