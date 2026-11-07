function scroll() {
    //Message encoded with '-' line seperators and first character of each line used for justify L, C, R
    this.line_spacing = 1.5;
    this.percentage_at_full = 0.9;
    this.frac_fade = 0.1;  
    this.scroll_depth = 0.3;
    this.scaling_function_quadin = function(f) {
		return 1.0 - ((1.0 - f) * (1.0 - f)); //QUAD IN
	}
}

scroll.prototype.setup = function(image, x, y, w, h, border, text, font_name, font_size, r, g, b, a) {
    this.image = image;
    this.x = x;
    this.y = y;
    this.w = w;
    this.h = h;
    this.r = r;
    this.g = g;
    this.b = b;
    this.a = a;
    this.border = border;
    this.text_raw = text;
    this.half_w = 0.5 * this.w;
    this.half_h = 0.5 * this.h;             
    this.bottom = this.y - this.half_h;
    this.top = this.y + this.half_h;
    this.min_buffer = 5.0;
    this.font_name = font_name;
    this.font_size = font_size;
    this.depth_text = 0.1;

    this.text_left = this.x - this.half_w + this.border;
    this.text_right = this.x + this.half_w - this.border;
    this.text_centre = 0.5 * (this.text_left + this.text_right);

    this.text_array = this.text_raw.split("-");
    this.num_lines = this.text_array.length;
    this.justify = [];
    this.start_x = [];
    for(var l = 0; l < this.num_lines; l++) {
        this.justify[l] = this.text_array[l].charAt(0);
        //remove first char
        this.text_array[l] = this.text_array[l].substr(1);
        switch(this.justify[l]) {
	        case "L":
	                        this.start_x[l] = this.text_left;
	        break;
	        case "C":
	                        this.start_x[l] = this.text_centre;
	        break;
	        case "R":
	                        this.start_x[l] = this.text_right;
	        break;
        }
    }
    //Final line appears in the middle at the end
    this.final_message = this.text_array[this.text_array.length - 1];
    this.num_lines--; //we ignore the final now

    this.distance_to_scroll = (this.num_lines * (this.line_spacing * this.font_size)) + this.h + this.font_size + this.min_buffer;
    this.start_y = [];
    for(var l = 0; l < this.num_lines; l++) {
                    this.start_y[l] = this.bottom - (l * this.line_spacing * this.font_size);
    }
}

scroll.prototype.display_scrolling_message = function(fraction) {
    if(fraction < this.frac_fade) {
        var f = fraction / this.frac_fade;
        this.drawscroll(this.scaling_function_quadin(f));
    }             
    else {
	    var f = (fraction - this.frac_fade) / (1.0 - this.frac_fade);
	    this.drawscroll(1.0);
	    for(var l = 0; l < this.num_lines; l++) {
            var y = this.start_y[l] + (f * this.distance_to_scroll);
            var x = this.start_x[l];
            var justify = "";
            switch(this.justify[l]) {
            case "L":
                            justify = "left";
            break;
            case "C":
                            justify = "centre";
            break;
            case "R":
                            justify = "right";
            break;
            }
            var opacity = 0.0;
            if(y > this.bottom && y < this.top) {
                var ft = (y - this.bottom) / this.h;
                var extra = 1.0 - this.percentage_at_full;
                extra *= 0.5;
                if(ft <= extra) {
                    opacity = ft / extra;                                                        
                }
                else if (ft > 1.0 - extra) {
                    opacity = 1.0 - ((ft - (1.0 - extra)) / extra)
                }
                else {
                    opacity = 1.0;
                }
            }
            graphics.requestDrawString(	false, 
				this.text_array[l], 
				this.font_name,
				this.font_size,
				x,
				y, 
				this.depth_text, 
				this.justify[l], 
				this.r * opacity, 
				this.g * opacity, 
				this.b * opacity, 
				this.a * opacity
				);
	    }
    }
}

scroll.prototype.drawscroll = function(fraction) {
	graphics.requestDraw(false, 
		 false, 
		 this.image, 
		 this.x, 
		 this.y,
		 this.w, 
		 this.h, 
		 0.0, 
		 this.scroll_depth, 
		 fraction,
		 fraction,
		 fraction,
		 fraction,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);
}
 
scroll.prototype.display_final_message = function(fraction) {
				this.drawscroll(1.0);
                graphics.requestDrawString(false, 
					this.final_message, 
					this.font_name,
					this.font_size,
					0.0,
					0.0, 
					this.depth_text, 
					"centre", 
					this.r * fraction, 
					this.g * fraction, 
					this.b * fraction, 
					this.a * fraction
					);
}
