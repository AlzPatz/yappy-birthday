function landscapeObject(main) {
	this.main = main;
	this.x = 0.0;
	this.y = 0.0;
	this.w = 800.0;
	this.h = 600.0;
}

landscapeObject.prototype.update = function() {
	//Draw the static landscape
	graphics.requestDraw(false, 
		 false, 
		 "landscape", 
		 this.x, 
		 this.y,
		 this.w, 
		 this.h, 
		 0.0, 
		 this.main.depth_landscape, 
		 1.0,
		 1.0,
		 1.0,
		 1.0,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);

	graphics.requestDraw(false, 
		 false, 
		 "landscape-front", 
		 this.x, 
		 this.y,
		 this.w, 
		 this.h, 
		 0.0, 
		 this.main.depth_landscape_front, 
		 1.0,
		 1.0,
		 1.0,
		 1.0,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);
}
