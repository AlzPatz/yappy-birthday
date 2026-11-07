function arrowManagerObject(main, logic) {
	this.main = main;
	this.logic = logic;

	this.arrows = [];
	for(var a = 0; a < this.main.max_num_arrows; a++) {
		this.arrows[a] = new Object();
		this.arrows[a].active = false;
	}
}

arrowManagerObject.prototype.fireArrow = function(power, position_x, position_y, dir_x, dir_y) {
	for(var a = 0; a < this.main.max_num_arrows; a++) {
		if(!this.arrows[a].active) {
			this.arrows[a].opacity = 1.0;
			this.arrows[a].active = true;
			this.arrows[a].canCollide = true; //Will tweak this so arrows on the ground don't pop balloons
			this.arrows[a].isFrozen = false;
			this.arrows[a].power = power;
			this.arrows[a].count = 0.0;
			this.arrows[a].x = position_x;
			this.arrows[a].y = position_y;
			this.arrows[a].nx = dir_x;
			this.arrows[a].ny = dir_y;
			var v = this.main.arrow_min_speed + (power * this.main.arrow_delta_speed);
			this.arrows[a].vx = this.arrows[a].nx * v;
			this.arrows[a].vy = this.arrows[a].ny * v;
			this.arrows[a].angle = 0.0; // gets set on draw..
			this.arrows[a].tip_x = this.arrows[a].x + (this.arrows[a].nx * this.main.half_arrow_length);
			this.arrows[a].tip_y = this.arrows[a].y + (this.arrows[a].ny * this.main.half_arrow_length);
			a = this.main.max_num_arrows; //short cut and drop
		}
	}
}

arrowManagerObject.prototype.update = function() {
	for(var a = 0; a < this.main.max_num_arrows; a++) {
		if(this.arrows[a].active) {
			//Everything in terms of physics of arrows is done in terms of real world distances...
			var x = this.arrows[a].x * this.main.pixels_to_metres;
			var y = this.arrows[a].y * this.main.pixels_to_metres;
			
			var vx = this.arrows[a].vx; //Velocity already in metres per second...
			var vy = this.arrows[a].vy;
			if(!this.arrows[a].isFrozen) {
				vy += this.main.arrow_gravity * frameTimer.seconds;

				x += vx * frameTimer.seconds;
				y += vy * frameTimer.seconds;

				this.arrows[a].x = x * this.main.metres_to_pixels;
				this.arrows[a].y = y * this.main.metres_to_pixels;

				this.arrows[a].vx = vx;
				this.arrows[a].vy = vy;

				var vel = Math.sqrt((vx * vx) + (vy * vy));
				this.arrows[a].nx = vx / vel;
				this.arrows[a].ny = vy / vel;
			}

			this.arrows[a].count += frameTimer.seconds;
			if(this.arrows[a].count > this.main.arrow_lifetime) {
				this.arrows[a].count = this.main.arrow_lifetime;
			}
			var f = this.arrows[a].count / this.main.arrow_lifetime;
			if(f > 1.0 - this.main.arrow_fade_life_percentage) {
				this.arrows[a].opacity = 1.0 - ((f - (1.0 - this.main.arrow_fade_life_percentage)) / this.main.arrow_fade_life_percentage);
			}
			else {
				this.arrows[a].opacity = 1.0;
			}

			//Work out the angle.. Draw
			this.arrows[a].angle = -90.0 + (Math.atan2(this.arrows[a].ny, this.arrows[a].nx) * (180.0 / Math.PI));

			//Work out the tip as prob useful later...
			this.arrows[a].tip_x = this.arrows[a].x + (this.arrows[a].nx * this.main.half_arrow_length);
			this.arrows[a].tip_y = this.arrows[a].y + (this.arrows[a].ny * this.main.half_arrow_length);

			//Draw the arrow
			graphics.requestDraw(false, 
				 false, 
				 "arrow", 
				 this.arrows[a].x, 
				 this.arrows[a].y,
				 this.main.arrow_length, 
				 this.main.arrow_height, 
				 this.arrows[a].angle + 90, 
				 this.main.depth_game_arrow_in_flight + (0.001 * a), 
				 this.arrows[a].opacity, 
				 this.arrows[a].opacity, 
				 this.arrows[a].opacity,
				 this.arrows[a].opacity,
				 0.0, 
				 0.0,
				 1.0,
				 1.0);

			if(this.arrows[a].count == this.main.arrow_lifetime) {
				this.arrows[a].active = false;
			}
		}
	}
}
