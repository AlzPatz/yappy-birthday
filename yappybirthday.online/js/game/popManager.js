function popManagerObject(main) {
	this.main = main;
	this.scaling_function_quadin = function(f) {
		return 1.0 - ((1.0 - f) * (1.0 - f)); //QUAD IN
	}
}

popManagerObject.prototype.init = function() {
	this.pops = [];
	for(var p = 0; p < this.main.max_num_pops; p++) {
		this.pops[p] = new Object();
		this.pops[p].active = false;
	}
}

popManagerObject.prototype.createPop = function(x, y) {
	for(var p = 0; p < this.main.max_num_pops; p++) {
		if(!this.pops[p].active) {
			this.pops[p].active = true;
			this.pops[p].x = x;
			this.pops[p].y = y;
			this.pops[p].life = this.main.pop_life_time;
			p = this.main.max_num_pops; // Short cut drop out
		}
	}
	sound.play("pop");
}

popManagerObject.prototype.update = function() {
	for(var p = 0; p < this.main.max_num_pops; p++) {
		if(this.pops[p].active) {
			if(this.pops[p].life == 0.0) {
				this.pops[p].active = false;
			}
			else {
				this.pops[p].life -= frameTimer.seconds;
				if(this.pops[p].life < 0.0) {
					this.pops[p].life = 0.0;
				}
				var fff = this.pops[p].life / this.main.pop_life_time;
				if(fff <= this.main.pop_frac_fading) {
					fff = fff / this.pop_frac_fading;
				} else {
					fff = 1.0;
				}	
				var opacity = this.scaling_function_quadin(fff);
				graphics.requestDraw(false, 
					false, 
					"pop", 
					this.pops[p].x, 
					this.pops[p].y,
					this.main.pop_dimension, 
					this.main.pop_dimension, 
					0.0, 
					this.main.depth_game_pop + (0.001 * p), 
					opacity, 
					opacity, 
					opacity,
					opacity,
					0.0, 
					0.0,
					1.0,
					1.0);
			}
		}
	}
}
