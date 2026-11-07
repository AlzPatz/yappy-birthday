function targetObject(main, logic) {
	this.main = main;
	this.logic = logic;

	this.x = 320.0;
	this.y = -180.0;
	this.w = 122.0;
	this.h = 123.0;
}

targetObject.prototype.draw = function(fraction) {
	graphics.requestDraw(false, 
		 false, 
		 "target", 
		 this.x, 
		 this.y,
		 this.w, 
		 this.h, 
		 0.0, 
		 this.main.depth_target, 
		 fraction,
		 fraction,
		 fraction,
		 fraction,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);
}