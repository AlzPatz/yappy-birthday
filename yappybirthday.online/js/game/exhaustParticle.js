function exhaustParticle(logic) {
	this.logic = logic;
	this.active = false;
	this.timer;
	this.lifespan;
	this.x;
	this.y;
	this.vx;
	this.vy;
	this.r0;
	this.r1;
	this.g0;
	this.g1;
	this.b0;
	this.b1;
	this.size;
	this.r;
	this.g;
	this.b;
	this.a;
	this.fraction;
}

exhaustParticle.prototype.initialise = function(x, y, vx, vy, size, lifespan, r0, r1, g0, g1, b0, b1) {
	this.timer = 0.0;
	this.active = true;
	this.lifespan = lifespan;
	this.x = x;
	this.y = y;
	this.vx = vx;
	this.vy = vy;
	this.size = size;
	this.r0 = r0;
	this.r1 = r1;
	this.g0 = g0;
	this.g1 = g1;
	this.b0 = b0;
	this.b1 = b1;
}

exhaustParticle.prototype.update = function() {
	this.x += frameTimer.seconds * this.vx;
	this.vy += frameTimer.seconds * this.logic.main.bg_gravity;
	this.y += frameTimer.seconds * this.vy;
	//Dampen Velocity?
	this.vx *= this.logic.main.bg_thrust_velocity_dampening * frameTimer.seconds;
	this.vy *= this.logic.main.bg_thrust_velocity_dampening * frameTimer.seconds;
	this.timer += frameTimer.seconds;
	if(this.timer > this.lifespan) {
		this.active = false;
		this.timer = this.lifespan;
	}
	this.fraction = this.timer / this.lifespan;
	this.fraction_inverse = 1.0 - this.fraction;
	this.r = this.r0 + (this.fraction * (this.r1 - this.r0));
	this.g = this.g0 + (this.fraction * (this.g1 - this.g0));
	this.b = this.b0 + (this.fraction * (this.b1 - this.b0));
	this.a = 1.0 - this.fraction;
	this.r *= this.a;
	this.g *= this.g;
	this.b *= this.b;

	//DRAW
	graphics.requestDraw(false, 
			 false, 
			 "bg_particle", 
			 this.x, 
			 this.y,
			 this.size, 
			 this.size, 
			 0.0, 
			 this.logic.main.depth_bg_firework_exhaust, 
			 this.r, this.g, this.b, this.a, 
			 0.0, 
			 0.0,
			 1.0,
			 1.0);
}