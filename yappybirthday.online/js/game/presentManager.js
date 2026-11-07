function presentManagerObject(main, scene) {
	this.main = main;
	this.scene = scene;
}

presentManagerObject.prototype.reset = function() {
	this.presents = [];
	for(var p = 0; p < this.main.game_max_number_presents; p++) {
		this.presents[p] = new Object();
		this.presents[p].active = false;
	}
}

presentManagerObject.prototype.createPresent = function(x, y, vx, vy, vr, type) {
	for(var p = 0; p < this.main.game_max_number_presents; p++) {
		if(!this.presents[p].active) {
			this.presents[p].x = x;
			this.presents[p].y = y;
			this.presents[p].hitbox_index = this.scene.hitboxManager.createAndRegisterInitialHitboxForPresent(this.presents[p]);
			if(this.presents[p].hitbox_index == -1) {
				console.log("Failed to get hitbox");
			}
			this.presents[p].active = this.presents[p].hitbox_index != -1;
			this.presents[p].isFrozen = false;
			this.presents[p].life = 1.0;
			this.presents[p].vx = vx; //In m/s already
			this.presents[p].vy = vy; //In m/s already
			this.presents[p].vr = vr; //Degress per second
			this.presents[p].type = type; //Numerical corresponding to different textures that are numbered
			this.presents[p].angle = 0.0;
			this.presents[p].opacity = 1.0;
			p = this.main.game_max_number_presents; //Shortcut skip
		}
	}
}

presentManagerObject.prototype.destroyPresent = function(present) {
	present.active = false;
}

presentManagerObject.prototype.update = function() {
	for(var p = 0; p < this.main.game_max_number_presents; p++) {
		if(this.presents[p].active) {
			if(!this.presents[p].isFrozen) {
				var x = this.presents[p].x * this.main.pixels_to_metres;
				var y = this.presents[p].y * this.main.pixels_to_metres;
				var vx = this.presents[p].vx; //Velocity already in metres per second...
				var vy = this.presents[p].vy;
				vy += this.main.present_gravity * frameTimer.seconds; //same grav as arrows... think otherwise would be annoying
				x += vx * frameTimer.seconds;
				y += vy * frameTimer.seconds;
				this.presents[p].angle += this.presents[p].vr * frameTimer.seconds;
				if(this.presents[p].angle > 360.0) {
					this.presents[p].angle -= 360.0;
				}
				this.presents[p].x = x * this.main.metres_to_pixels;
				this.presents[p].y = y * this.main.metres_to_pixels;
				this.presents[p].vx = vx;
				this.presents[p].vy = vy;

				//Update HitBox..
				this.scene.hitboxManager.updateBestHitboxForPresent(this.presents[p]);

				//Check if hitting the ground
				if(this.scene.hitboxManager.hitboxes[this.presents[p].hitbox_index].y < (this.scene.logic.cameraWorldBottom + (this.scene.level.platform_h - 50.0))) { //HARDCODER BOY
					this.presents[p].isFrozen = true;
					this.presents[p].life = 1.0;
					this.scene.hitboxManager.deregisterHitBox(this.presents[p].hitbox_index);
				}
			}
			else {
				this.presents[p].life -= this.main.present_fade_speed * frameTimer.seconds;
				if(this.presents[p].life < 0.0) {
					this.presents[p].life = 0.0;
				}
			}
			this.presents[p].opacity = this.presents[p].life;

			//Draw the present
			graphics.requestDraw(false, 
				 false, 
				 "present_" + this.presents[p].type, 
				 this.presents[p].x, 
				 this.presents[p].y,
				 this.main.present_width, 
				 this.main.present_height, 
				 this.presents[p].angle, 
				 this.main.depth_game_present_in_flight + (0.001 * p), 
				 this.presents[p].opacity, 
				 this.presents[p].opacity, 
				 this.presents[p].opacity,
				 this.presents[p].opacity,
				 0.0, 
				 0.0,
				 1.0,
				 1.0);

			//Check for dead 
			if(this.presents[p].isFrozen && this.presents[p].life == 0.0) {
				this.presents[p].active = false;
				this.scene.hitboxManager.deregisterHitBox(this.presents[p].hitbox_index);
			}
		}
	}
}
